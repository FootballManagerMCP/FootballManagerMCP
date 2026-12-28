using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Application.ResultErrors;
using FootballManager.Application.Services;
using FootballManager.Domain.Matches.Editing;
using FootballManager.Domain.Tactics.Editing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace FootballManager.Tests;

public class MatchEditingServiceTests
{
    // On the pitch.
    private const int Striker = 9;
    private const int Winger = 11;

    // On the bench, and one who came on and went off again.
    private const int Forward = 20;
    private const int Midfielder = 21;
    private const int Used = 22;

    private readonly IMatchEditorGameClient _game = Substitute.For<IMatchEditorGameClient>();
    private readonly MatchEditingService _editing;

    public MatchEditingServiceTests()
    {
        _game.GetMatchAsync(Arg.Any<CancellationToken>()).Returns(_ => Match());
        _game.SetMentalityAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(call => new WriteOutcome("Balanced", call.ArgAt<string>(0)));
        _game.SetTeamInstructionAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call => new WriteOutcome("StandardTempo", call.ArgAt<string>(1)));
        _editing = new MatchEditingService(_game);
    }

    [Fact]
    public async Task No_match_being_played_is_not_found()
    {
        _game.GetMatchAsync(Arg.Any<CancellationToken>()).Returns((EditableMatch?)null);

        var result = await _editing.ChangeMatchAsync(new MatchChanges { Mentality = "Attacking" }, apply: true);

        Assert.True(result.HasError<EntityDoesNotExistError>());
    }

    [Fact]
    public async Task A_dry_run_plans_every_change_and_writes_nothing()
    {
        var edit = (await _editing.ChangeMatchAsync(Everything(), apply: false)).Value;

        Assert.False(edit.Applied);
        Assert.Equal(("63:12", "Barry Town"), (edit.Clock, edit.Opponent));
        Assert.Equal(["Mentality", "Team instruction", "Substitution"], edit.Steps.Select(step => step.Action));
        Assert.All(edit.Steps, step => Assert.Equal(EditStepStatus.Planned, step.Status));
        await NothingWritten();
    }

    [Fact]
    public async Task Changes_are_made_and_the_substitution_is_checked_on_the_pitch()
    {
        _game.GetPlacesAsync(Arg.Any<CancellationToken>()).Returns(Places(swapped: true));

        var edit = (await _editing.ChangeMatchAsync(Everything(), apply: true)).Value;

        Assert.All(edit.Steps, step => Assert.Equal(EditStepStatus.Done, step.Status));
        var substitution = edit.Steps[^1];
        Assert.Equal(("ST", "Striker", "Forward"), (substitution.Subject, substitution.From, substitution.To));
        await _game.Received(1).SubstituteAsync(
            Arg.Is<IReadOnlyCollection<(int Off, int On)>>(places => places.Single().Off == 10 && places.Single().On == 11), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task A_substitution_the_game_didnt_take_is_a_failure()
    {
        _game.GetPlacesAsync(Arg.Any<CancellationToken>()).Returns(Places(swapped: false));

        var edit = (await _editing.ChangeMatchAsync(Substitution(Striker, Forward), apply: true)).Value;

        Assert.Equal(EditStepStatus.Failed, Assert.Single(edit.Steps).Status);
    }

    // The game may have taken them: saying they weren't made would have them sent again.
    [Fact]
    public async Task Substitutions_the_game_stopped_answering_on_may_have_been_made()
    {
        _game.GetPlacesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new GameUnavailableException("busy"));

        var result = await _editing.ChangeMatchAsync(Substitution(Striker, Forward), apply: true);

        var step = Assert.Single(result.Value.Steps);
        Assert.Equal(EditStepStatus.Failed, step.Status);
        Assert.Contains("may have been made", step.Detail);
    }

    [Fact]
    public async Task A_failed_change_stops_the_substitutions_after_it()
    {
        _game.SetMentalityAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).ThrowsAsync(new GameRejectedException("refused"));

        var edit = (await _editing.ChangeMatchAsync(Everything(), apply: true)).Value;

        Assert.Equal([EditStepStatus.Failed, EditStepStatus.Skipped, EditStepStatus.Skipped], edit.Steps.Select(step => step.Status));
        await _game.DidNotReceiveWithAnyArgs().SubstituteAsync(default!);
    }

    [Fact]
    public async Task A_setting_already_held_is_unchanged_and_not_written()
    {
        var edit = (await _editing.ChangeMatchAsync(new MatchChanges { Mentality = "Balanced" }, apply: true)).Value;

        Assert.Equal(EditStepStatus.Unchanged, Assert.Single(edit.Steps).Status);
        await NothingWritten();
    }

    [Theory]
    [InlineData(Forward, Midfielder, "substitutions[0].playerOff")]
    [InlineData(Striker, Winger, "substitutions[0].playerOn")]
    [InlineData(Striker, Used, "substitutions[0].playerOn")]
    [InlineData(Striker, 999, "substitutions[0].playerOn")]
    [InlineData(Striker, Striker, "substitutions")]
    public async Task Only_a_player_on_the_pitch_goes_off_and_only_one_who_hasnt_played_comes_on(int off, int on, string property)
    {
        var result = await _editing.ChangeMatchAsync(Substitution(off, on), apply: true);

        Assert.Contains(result.Errors.OfType<ValidationError>(), error => error.PropertyName == property);
        await NothingWritten();
    }

    [Fact]
    public async Task Unknown_keys_are_refused_with_the_ones_there_are()
    {
        var result = await _editing.ChangeMatchAsync(
            new MatchChanges { Mentality = "Gung-ho", TeamInstructions = { ["Tempo"] = "Fast", ["Pressing"] = "More" } }, apply: true);

        var errors = result.Errors.OfType<ValidationError>().ToDictionary(error => error.PropertyName, error => error.ErrorMessages.Single());
        Assert.Contains("Balanced, Attacking", errors["mentality"]);
        Assert.Contains("StandardTempo, HigherTempo", errors["teamInstructions.Tempo"]);
        Assert.Contains("Tempo", errors["teamInstructions.Pressing"]);
        await NothingWritten();
    }

    [Fact]
    public async Task Instructions_need_the_games_list_of_them_but_the_rest_doesnt()
    {
        _game.GetMatchAsync(Arg.Any<CancellationToken>()).Returns(_ => Match(instructions: false));

        var instructions = await _editing.ChangeMatchAsync(new MatchChanges { TeamInstructions = { ["Tempo"] = "HigherTempo" } }, apply: false);
        var mentality = await _editing.ChangeMatchAsync(new MatchChanges { Mentality = "Attacking" }, apply: false);

        Assert.Contains("tactics screen", Assert.Single(instructions.Errors.OfType<ValidationError>()).ErrorMessages.Single());
        Assert.True(mentality.IsSuccess);
    }

    [Fact]
    public async Task Nothing_asked_is_refused()
    {
        Assert.True((await _editing.ChangeMatchAsync(new MatchChanges(), apply: true)).HasError<ValidationError>());
    }

    private async Task NothingWritten()
    {
        await _game.DidNotReceiveWithAnyArgs().SetMentalityAsync(default!);
        await _game.DidNotReceiveWithAnyArgs().SetTeamInstructionAsync(default!, default!);
        await _game.DidNotReceiveWithAnyArgs().SubstituteAsync(default!);
    }

    private static MatchChanges Everything()
    {
        var changes = Substitution(Striker, Forward);
        changes.Mentality = "Attacking";
        changes.TeamInstructions = new() { ["Tempo"] = "HigherTempo" };
        return changes;
    }

    private static MatchChanges Substitution(int off, int on)
    {
        return new MatchChanges { Substitutions = [new SubstitutionChange { PlayerOff = off, PlayerOn = on }] };
    }

    private static EditableMatch Match(bool instructions = true)
    {
        return new EditableMatch
        {
            Opponent = "Barry Town",
            Clock = "63:12",
            Period = "SecondHalf",
            Mentality = "Balanced",
            Mentalities = [new TacticOption("Balanced", "Équilibrée"), new TacticOption("Attacking", "Offensive")],
            TeamInstructions = instructions
                ?
                [
                    new TeamInstructionOptions
                    {
                        Key = "Tempo",
                        Current = "StandardTempo",
                        Options = [new TacticOption("StandardTempo", null), new TacticOption("HigherTempo", null)]
                    }
                ]
                : [],
            Places = Places(swapped: false)
        };
    }

    private static List<MatchPlace> Places(bool swapped)
    {
        return
        [
            new MatchPlace { Index = 9, PlayerId = Winger, Name = "Winger", IsOnPitch = true, Position = "AML", HasPlayed = true },
            new MatchPlace { Index = 10, PlayerId = Striker, Name = "Striker", IsOnPitch = !swapped, Position = swapped ? null : "ST", HasPlayed = true },
            new MatchPlace { Index = 11, PlayerId = Forward, Name = "Forward", IsOnPitch = swapped, Position = swapped ? "ST" : null, HasPlayed = swapped },
            new MatchPlace { Index = 12, PlayerId = Midfielder, Name = "Midfielder" },
            new MatchPlace { Index = 13, PlayerId = Used, Name = "Used", HasPlayed = true }
        ];
    }
}
