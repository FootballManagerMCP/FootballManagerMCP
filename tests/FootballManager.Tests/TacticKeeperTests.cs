using FluentResults;
using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Application.ResultErrors;
using FootballManager.Application.Services;
using FootballManager.Domain.Tactics;
using FootballManager.Domain.Tactics.Editing;
using FootballManager.Domain.Tactics.Opposition;
using NSubstitute;

namespace FootballManager.Tests;

public class TacticKeeperTests
{
    private readonly ITacticsGameClient _tactics = Substitute.For<ITacticsGameClient>();
    private readonly ITacticEditorGameClient _editor = Substitute.For<ITacticEditorGameClient>();
    private readonly IOppositionInstructionsGameClient _opposition = Substitute.For<IOppositionInstructionsGameClient>();
    private readonly ITacticEditingService _editing = Substitute.For<ITacticEditingService>();
    private readonly IOppositionInstructionsService _oppositionEditing = Substitute.For<IOppositionInstructionsService>();
    private readonly TacticKeeper _keeper;
    private string _tempo = "TempoNone";

    public TacticKeeperTests()
    {
        _tactics.GetTacticsAsync().ReturnsForAnyArgs(_ => Tactics(_tempo));
        _editor.GetTacticAsync().ReturnsForAnyArgs(new EditableTactic
        {
            ActiveSlot = 2, Bench = [new() { Index = 11, PlayerId = 50 }, new() { Index = 12 }]
        });
        _opposition.GetAsync().ReturnsForAnyArgs(new OppositionInstructions
        {
            Players =
            [
                new() { PlayerId = 90, UsesOwnInstructions = true, Instructions = new() { Tackling = "Hard" } },
                new() { PlayerId = 91, UsesOwnInstructions = false }
            ]
        });
        _editing.SetTacticAsync(default!, default).ReturnsForAnyArgs(_ =>
        {
            _tempo = "TempoNone";
            return Result.Ok(new TacticEdit());
        });
        _oppositionEditing.SetAsync(default!, default).ReturnsForAnyArgs(Result.Ok(new OppositionInstructionsEdit()));
        _keeper = new TacticKeeper(_tactics, _editor, _opposition, _editing, _oppositionEditing);
    }

    [Fact]
    public async Task The_whole_tactic_is_read_as_the_edits_that_set_it()
    {
        var kept = await _keeper.ReadAsync();

        Assert.Equal((2, "Balanced"), (kept.Tactic.Slot, kept.Tactic.Mentality));
        Assert.Equal(["Tempo"], kept.Tactic.TeamInstructions.Keys);
        Assert.Equal([50], kept.Tactic.Bench!);
        Assert.Equal(11, kept.Tactic.Lineup.Count);
        var slot = kept.Tactic.Lineup[0];
        Assert.Equal(("DC", "CentreBack", "DM"), (slot.Position!.InPossession, slot.Role!.OutOfPossession, slot.MarkingTarget));
        Assert.Equal(["MarkSpecificPosition"], slot.Instructions!.OutOfPossession!);
        var opponent = Assert.Single(kept.Opposition);
        Assert.Equal(("Hard", "None"), (opponent.Instructions.Tackling, opponent.Instructions.TightMarking));
    }

    [Fact]
    public async Task A_tactic_the_game_left_alone_isnt_written()
    {
        Assert.Empty(await _keeper.PutBackAsync(await _keeper.ReadAsync()));

        await _editing.DidNotReceiveWithAnyArgs().SetTacticAsync(default!, default);
    }

    [Fact]
    public async Task A_tactic_the_game_undid_is_set_again()
    {
        var kept = await _keeper.ReadAsync();
        _tempo = "HigherTempo";

        Assert.Contains("read back the same", Assert.Single(await _keeper.PutBackAsync(kept)));

        await _editing.Received(1).SetTacticAsync(kept.Tactic, true, Arg.Any<CancellationToken>());
        await _oppositionEditing.Received(1).SetAsync(kept.Opposition, true, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task A_tactic_that_doesnt_come_back_is_told()
    {
        var kept = await _keeper.ReadAsync();
        _editing.SetTacticAsync(default!, default).ReturnsForAnyArgs(Result.Fail<TacticEdit>(new ValidationError("lineup", ["Player gone"])));
        _tempo = "HigherTempo";

        var note = Assert.Single(await _keeper.PutBackAsync(kept));

        Assert.Contains("not all could be set again", note);
        Assert.Contains("Player gone", note);
    }

    [Fact]
    public async Task A_part_the_game_leaves_out_stops_the_reading()
    {
        var tactics = Tactics("TempoNone");
        tactics.Active.Lineup[3].OutOfPossession.Instructions = null;
        _tactics.GetTacticsAsync().ReturnsForAnyArgs(tactics);

        await Assert.ThrowsAsync<GameUnavailableException>(() => _keeper.ReadAsync());
    }

    private static TeamTactics Tactics(string tempo)
    {
        return new TeamTactics
        {
            TeamName = "Team",
            Active = new ActiveTactic
            {
                MentalityKey = "Balanced",
                TeamInstructions = new() { ["Tempo"] = tempo, ["SupportingRunsCombined"] = null },
                Lineup = Enumerable.Range(0, 11).Select(index => new LineupPosition
                {
                    Index = index, PlayerId = index + 1, InPossession = Assignment([]), OutOfPossession = Assignment([
                        new() { Group = "MarkingTarget", Key = "MarkSpecificPosition", Target = "DM" },
                        new() { Group = "HoldPosition", Key = "HoldPosition", Locked = true }
                    ])
                }).ToList()
            }
        };
    }

    private static PositionAssignment Assignment(List<PlayerInstruction> instructions)
    {
        return new() { Position = new(PitchPosition.DC), RoleKey = "CentreBack", Instructions = instructions };
    }
}
