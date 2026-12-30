using FootballManager.Application.Interfaces;
using FootballManager.Application.ResultErrors;
using FootballManager.Application.Services;
using FootballManager.Domain.Tactics.Editing;
using NSubstitute;

namespace FootballManager.Tests;

// Whom a player marks: a position by its code, or an opponent by name, once the slot holds the instruction for it.
public class MarkingTargetTests
{
    private const int Slot = 5;
    private const int Player = Slot + 1;

    private static readonly MarkingTarget Playmaker = new(8192, "AMC");
    private static readonly MarkingTarget Striker = new(16384, "ST");
    private static readonly MarkingTarget Hinshelwood = new(8, "Jack Hinshelwood (AM (C))");
    private static readonly MarkingTarget Andres = new(6, "Chema Andrés (DM (CL))");
    private static readonly MarkingTarget Minteh = new(7, "Yankuba Minteh (AM (R))");

    private readonly ITacticEditorGameClient _game = Substitute.For<ITacticEditorGameClient>();
    private readonly TacticEditingService _editing;
    private string _instruction = TacticEditingService.NoInstruction;
    private MarkingTarget? _held;

    public MarkingTargetTests()
    {
        _game.GetOptionsAsync(Arg.Any<CancellationToken>()).Returns(new TacticOptions
        {
            ActiveSlot = 1,
            PlayerInstructions =
            [
                new PlayerInstructionGroup
                {
                    Key = MarkingInstructions.Group,
                    InPossession = false,
                    Options =
                    [
                        new TacticOption(MarkingInstructions.Player, null), new TacticOption(MarkingInstructions.Position, null),
                        new TacticOption(TacticEditingService.NoInstruction, null)
                    ]
                }
            ]
        });
        _game.GetTacticAsync(Arg.Any<CancellationToken>()).Returns(_ => new EditableTactic
        {
            ActiveSlot = 1,
            Slots = [1],
            Lineup = Enumerable.Range(0, 11).Select(index => new EditableSlot { Index = index, PlayerId = index + 1, PlayerName = $"Player {index + 1}" }).ToList(),
            Squad = Enumerable.Range(1, 11).ToDictionary(id => id, id => $"Player {id}")
        });
        _game.GetPlayerInstructionsAsync(Arg.Any<int>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(_ => new Dictionary<string, PlayerInstructionSetting> { [MarkingInstructions.Group] = new(_instruction, false) });
        _game.SetPlayerInstructionAsync(default, default, default!, default!).ReturnsForAnyArgs(call =>
        {
            var before = _instruction;
            _instruction = call.ArgAt<string>(3);
            return new WriteOutcome(before, _instruction);
        });
        _game.GetMarkingTargetsAsync(Slot, Arg.Any<CancellationToken>()).Returns(_ => new MarkingTargets(_instruction, _held, _instruction switch
        {
            MarkingInstructions.Position => [Playmaker, Striker],
            MarkingInstructions.Player => [Hinshelwood, Andres, Minteh],
            _ => []
        }));
        _game.SetMarkingTargetAsync(default, default!).ReturnsForAnyArgs(call =>
        {
            _held = call.Arg<MarkingTarget>();
            return _held?.Value;
        });
        _editing = new TacticEditingService(_game);
    }

    [Fact]
    public async Task A_position_is_written_after_its_instruction()
    {
        var edit = await EditAsync(MarkingInstructions.Position, "amc");

        Assert.Equal(["Player instruction", "Marking target"], edit.Steps.Select(step => step.Action));
        Assert.All(edit.Steps, step => Assert.Equal(EditStepStatus.Done, step.Status));
        Assert.Equal(Playmaker, _held);
        Assert.Empty(edit.Notes);
    }

    [Theory]
    [InlineData("Jack Hinshelwood")]
    [InlineData("hinshelwood")]
    [InlineData("Jack Hinshelwood (AM (C))")]
    public async Task An_opponent_is_found_by_name(string name)
    {
        await EditAsync(MarkingInstructions.Player, name);

        Assert.Equal(Hinshelwood, _held);
    }

    [Fact]
    public async Task An_opponent_is_found_without_the_accents_of_the_name()
    {
        await EditAsync(MarkingInstructions.Player, "Andres");

        Assert.Equal(Andres, _held);
    }

    [Theory]
    [InlineData("Haaland", "Jack Hinshelwood (AM (C)), Chema Andrés")]
    [InlineData("in", "Jack Hinshelwood (AM (C)), Yankuba Minteh (AM (R)).")]
    [InlineData(" ", "Jack Hinshelwood (AM (C)), Chema Andrés")]
    public async Task A_name_that_fits_none_or_several_fails_with_the_choices(string name, string choices)
    {
        var edit = await EditAsync(MarkingInstructions.Player, name);

        var step = edit.Steps[^1];
        Assert.Equal(EditStepStatus.Failed, step.Status);
        Assert.Contains(choices, step.Detail);
        await _game.DidNotReceiveWithAnyArgs().SetMarkingTargetAsync(default, default!);
    }

    [Fact]
    public async Task A_dry_run_plans_the_target_and_writes_nothing()
    {
        var edit = await EditAsync(MarkingInstructions.Player, "Jack Hinshelwood", apply: false);

        Assert.All(edit.Steps, step => Assert.Equal(EditStepStatus.Planned, step.Status));
        Assert.Equal("Jack Hinshelwood", edit.Steps[^1].To);
        await _game.DidNotReceiveWithAnyArgs().SetMarkingTargetAsync(default, default!);
        await _game.DidNotReceiveWithAnyArgs().SetPlayerInstructionAsync(default, default, default!, default!);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task An_instruction_without_a_target_is_noted(bool apply)
    {
        var edit = await EditAsync(MarkingInstructions.Position, null, apply);

        Assert.Contains("without a target", Assert.Single(edit.Notes));
    }

    [Fact]
    public async Task A_target_already_held_needs_no_note_and_no_write()
    {
        (_instruction, _held) = (MarkingInstructions.Position, Playmaker);

        Assert.Empty((await EditAsync(MarkingInstructions.Position, null)).Notes);
        Assert.Equal(EditStepStatus.Unchanged, (await EditAsync(null, "AMC")).Steps.Single().Status);
        await _game.DidNotReceiveWithAnyArgs().SetMarkingTargetAsync(default, default!);
    }

    [Fact]
    public async Task A_target_alone_changes_the_one_the_slot_marks()
    {
        (_instruction, _held) = (MarkingInstructions.Position, Playmaker);

        var step = Assert.Single((await EditAsync(null, "ST")).Steps);

        Assert.Equal(("AMC", "ST", EditStepStatus.Done), (step.From, step.To, step.Status));
        Assert.Equal(Striker, _held);
    }

    [Fact]
    public async Task A_target_alone_fails_when_the_slot_marks_nobody_in_particular()
    {
        var step = Assert.Single((await EditAsync(null, "ST")).Steps);

        Assert.Equal(EditStepStatus.Failed, step.Status);
    }

    [Fact]
    public async Task A_target_the_game_doesnt_keep_is_a_failure()
    {
        _game.SetMarkingTargetAsync(default, default!).ReturnsForAnyArgs(0L);

        var step = (await EditAsync(MarkingInstructions.Position, "ST")).Steps[^1];

        Assert.Equal((EditStepStatus.Failed, "The game holds no target instead."), (step.Status, step.Detail));
    }

    [Fact]
    public async Task An_instruction_that_fails_skips_the_target()
    {
        _game.SetPlayerInstructionAsync(default, default, default!, default!)
            .ReturnsForAnyArgs(new WriteOutcome(TacticEditingService.NoInstruction, TacticEditingService.NoInstruction));

        var edit = await EditAsync(MarkingInstructions.Position, "ST");

        Assert.Equal([EditStepStatus.Failed, EditStepStatus.Skipped], edit.Steps.Select(step => step.Status));
        await _game.DidNotReceiveWithAnyArgs().GetMarkingTargetsAsync(default);
    }

    [Theory]
    [InlineData(MarkingInstructions.Position, "Jack Hinshelwood")]
    [InlineData("", "AMC")]
    public async Task A_target_that_doesnt_go_with_the_instructions_is_refused(string instruction, string target)
    {
        var result = await _editing.SetTacticAsync(Changes(instruction, target), apply: true);

        Assert.IsType<ValidationError>(Assert.Single(result.Errors));
    }

    private async Task<TacticEdit> EditAsync(string? instruction, string? target, bool apply = true)
    {
        return (await _editing.SetTacticAsync(Changes(instruction, target), apply)).Value;
    }

    // An empty instruction gives an empty list, null none.
    private static TacticChanges Changes(string? instruction, string? target)
    {
        return new TacticChanges
        {
            Slot = 1,
            Lineup =
            [
                new LineupChange
                {
                    PlayerId = Player,
                    MarkingTarget = target,
                    Instructions = instruction is null ? null : new ByPhase<List<string>> { OutOfPossession = instruction == "" ? [] : [instruction] }
                }
            ]
        };
    }
}
