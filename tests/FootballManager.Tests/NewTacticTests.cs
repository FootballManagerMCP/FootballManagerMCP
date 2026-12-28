using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Application.ResultErrors;
using FootballManager.Application.Services;
using FootballManager.Domain.Tactics.Editing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace FootballManager.Tests;

// An empty slot gets a new tactic, for a team that has none too.
public class NewTacticTests
{
    private const int BenchPlaces = 9;

    private readonly ITacticEditorGameClient _game = Substitute.For<ITacticEditorGameClient>();
    private readonly TacticEditingService _editing;
    private EditableTactic _tactic = Tactic();

    public NewTacticTests()
    {
        _game.GetOptionsAsync(Arg.Any<CancellationToken>()).Returns(Options());
        _game.GetTacticAsync(Arg.Any<CancellationToken>()).Returns(_ => _tactic);
        _game.When(game => game.CreateTacticAsync(Arg.Any<int>(), Arg.Any<string>(), Arg.Any<ByPhase<string>>(), Arg.Any<CancellationToken>()))
            .Do(call => _tactic = Tactic(slots: [.. _tactic.Slots, call.ArgAt<int>(0)], benchPlaces: BenchPlaces));
        _game.SetMentalityAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(call => new WriteOutcome(null, call.ArgAt<string>(0)));
        _editing = new TacticEditingService(_game);
    }

    [Fact]
    public async Task A_new_tactic_needs_a_style_and_both_formations()
    {
        var result = await _editing.SetTacticAsync(new TacticChanges { Slot = 1, Mentality = "Positive" }, apply: true);

        Assert.Equal(["style", "formation.inPossession", "formation.outOfPossession"], result.Errors.OfType<ValidationError>().Select(e => e.PropertyName));
        await _game.DidNotReceiveWithAnyArgs().CreateTacticAsync(default, default!, default!);
    }

    [Fact]
    public async Task A_new_tactic_goes_to_the_first_empty_slot()
    {
        _tactic = Tactic(slots: [1]);

        var result = await _editing.SetTacticAsync(Changes(slot: 3), apply: true);

        var error = Assert.Single(result.Errors.OfType<ValidationError>());
        Assert.Equal("slot", error.PropertyName);
        Assert.Contains("use slot 2", Assert.Single(error.ErrorMessages));
    }

    [Fact]
    public async Task A_new_tactic_holds_its_style_and_formations_from_the_start()
    {
        var edit = (await _editing.SetTacticAsync(Changes(slot: 1, mentality: "Positive"), apply: true)).Value;

        Assert.Equal([("Create tactic", EditStepStatus.Done), ("Mentality", EditStepStatus.Done)], edit.Steps.Select(step => (step.Action, step.Status)));
        Assert.Equal("Gegenpress, 4231DMWide / 44112DM", edit.Steps[0].To);
        await _game.DidNotReceiveWithAnyArgs().SetStyleAsync(default!);
        await _game.DidNotReceiveWithAnyArgs().SetFormationAsync(default, default!);
        await _game.DidNotReceiveWithAnyArgs().SwitchSlotAsync(default);
    }

    [Fact]
    public async Task A_dry_run_plans_the_tactic_and_what_goes_in_it_and_writes_nothing()
    {
        var changes = Changes(slot: 1, mentality: "Positive");
        changes.Lineup = Eleven();
        changes.Bench = [12, 13];

        var edit = (await _editing.SetTacticAsync(changes, apply: false)).Value;

        Assert.Equal(["Create tactic", "Mentality", "Lineup", "Bench"], edit.Steps.Select(step => step.Action));
        Assert.All(edit.Steps, step => Assert.Equal(EditStepStatus.Planned, step.Status));
        await _game.DidNotReceiveWithAnyArgs().CreateTacticAsync(default, default!, default!);
    }

    [Fact]
    public async Task Nothing_follows_a_tactic_the_game_didnt_create()
    {
        _game.CreateTacticAsync(Arg.Any<int>(), Arg.Any<string>(), Arg.Any<ByPhase<string>>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new GameRejectedException("The game didn't create a tactic in slot 1."));

        var edit = (await _editing.SetTacticAsync(Changes(slot: 1, mentality: "Positive"), apply: true)).Value;

        var step = Assert.Single(edit.Steps);
        Assert.Equal((EditStepStatus.Failed, "The game didn't create a tactic in slot 1."), (step.Status, step.Detail));
        await _game.DidNotReceiveWithAnyArgs().SetMentalityAsync(default!);
    }

    // The competition's bench size shows only once the team has a tactic.
    [Fact]
    public async Task A_bench_too_long_for_the_new_tactic_picks_nobody()
    {
        var changes = Changes(slot: 1);
        changes.Bench = [.. Enumerable.Range(12, BenchPlaces + 1)];

        var edit = (await _editing.SetTacticAsync(changes, apply: true)).Value;

        Assert.Equal(EditStepStatus.Failed, edit.Steps[^1].Status);
        Assert.Contains($"{BenchPlaces} places", edit.Steps[^1].Detail);
        await _game.DidNotReceiveWithAnyArgs().PickAsync(default, default);
    }

    [Fact]
    public async Task An_empty_eleven_is_flagged_when_no_lineup_is_given()
    {
        var edit = (await _editing.SetTacticAsync(Changes(slot: 1), apply: true)).Value;

        Assert.Contains(edit.Notes, note => note.Contains("starting eleven is empty"));
        Assert.Contains(edit.Notes, note => note.Contains("bench is empty"));
    }

    private static TacticChanges Changes(int slot, string? mentality = null)
    {
        return new TacticChanges
        {
            Slot = slot,
            Style = "Gegenpress",
            Mentality = mentality,
            Formation = new ByPhase<string> { InPossession = "4231DMWide", OutOfPossession = "44112DM" }
        };
    }

    private static List<LineupChange> Eleven()
    {
        string[] positions = ["GK", "DR", "DCR", "DCL", "DL", "DMR", "DML", "AMR", "AMC", "AML", "ST"];

        return positions
            .Select((position, index) => new LineupChange
            {
                PlayerId = index + 1,
                Position = new ByPhase<string> { InPossession = position, OutOfPossession = position }
            })
            .ToList();
    }

    private static TacticOptions Options()
    {
        List<TacticOption> formations = [new("4231DMWide", null), new("44112DM", null)];

        return new TacticOptions
        {
            Styles = [new TacticOption("Gegenpress", null)],
            Mentalities = [new TacticOption("Balanced", null), new TacticOption("Positive", null)],
            Formations = new ByPhase<List<TacticOption>> { InPossession = formations, OutOfPossession = formations }
        };
    }

    // A squad of 30, nobody picked: the game lists eleven empty places, and the bench's once there's a tactic.
    private static EditableTactic Tactic(List<int>? slots = null, int benchPlaces = 0)
    {
        return new EditableTactic
        {
            ActiveSlot = slots?.LastOrDefault() ?? 0,
            Slots = slots ?? [],
            Mentality = slots is null ? null : "Balanced",
            Lineup = Enumerable.Range(0, 11).Select(index => new EditableSlot { Index = index }).ToList(),
            Bench = Enumerable.Range(11, benchPlaces).Select(index => new BenchPlace { Index = index }).ToList(),
            Squad = Enumerable.Range(1, 30).ToDictionary(id => id, id => $"Player {id}")
        };
    }
}
