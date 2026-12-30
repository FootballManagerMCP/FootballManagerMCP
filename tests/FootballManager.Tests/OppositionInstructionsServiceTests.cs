using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Application.ResultErrors;
using FootballManager.Application.Services;
using FootballManager.Domain.Tactics.Editing;
using FootballManager.Domain.Tactics.Opposition;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace FootballManager.Tests;

// Instructions for single opponents: checked against the expected eleven, planned, and only written when applied.
public class OppositionInstructionsServiceTests
{
    private const int Winger = 101;
    private const int Striker = 102;
    private const int Follower = 103;

    private readonly IOppositionInstructionsGameClient _game = Substitute.For<IOppositionInstructionsGameClient>();
    private readonly OppositionInstructionsService _service;

    public OppositionInstructionsServiceTests()
    {
        _game.Options.Returns(new Dictionary<OppositionInstruction, List<string>>
        {
            [OppositionInstruction.TightMarking] = ["None", "Never", "Always"],
            [OppositionInstruction.TriggerPress] = ["None", "Never", "Always"],
            [OppositionInstruction.Tackling] = ["None", "Normal", "Easy", "Hard"],
            [OppositionInstruction.ShowOntoFoot] = ["None", "LeftFoot", "RightFoot", "WeakerFoot"]
        });
        _game.GetAsync(Arg.Any<CancellationToken>()).Returns(new OppositionInstructions
        {
            Players =
            [
                new OppositionPlayer { PlayerId = Winger, Name = "Winger", Index = 9, UsesOwnInstructions = true, Instructions = new() { TightMarking = "Always" } },
                new OppositionPlayer { PlayerId = Striker, Name = "Striker", Index = 10, UsesOwnInstructions = true },
                new OppositionPlayer { PlayerId = Follower, Name = "Follower", Index = 4 }
            ]
        });
        _game.SetAsync(default!, default, default!).ReturnsForAnyArgs(call => new WriteOutcome(null, call.ArgAt<string>(2)));
        _service = new OppositionInstructionsService(_game);
    }

    [Fact]
    public async Task A_dry_run_plans_every_change_and_writes_nothing()
    {
        var edit = (await SetAsync(apply: false, Change(Winger, new() { TightMarking = "None", ShowOntoFoot = "LeftFoot" }))).Value;

        Assert.False(edit.Applied);
        Assert.Equal(
            [("Winger: TightMarking", "Always", "None", EditStepStatus.Planned), ("Winger: ShowOntoFoot", "None", "LeftFoot", EditStepStatus.Planned)],
            edit.Steps.Select(step => (step.Subject!, step.From!, step.To!, step.Status)));
        await _game.DidNotReceiveWithAnyArgs().SetAsync(default!, default, default!);
    }

    [Fact]
    public async Task Applied_changes_reach_only_the_players_and_instructions_named()
    {
        var edit = (await SetAsync(apply: true, Change(Winger, new() { TriggerPress = "Always" }), Change(Striker, new() { Tackling = "Hard" }))).Value;

        Assert.All(edit.Steps, step => Assert.Equal(EditStepStatus.Done, step.Status));
        await _game.ReceivedWithAnyArgs(2).SetAsync(default!, default, default!);
        await _game.Received().SetAsync(Arg.Is<OppositionPlayer>(p => p.Index == 9), OppositionInstruction.TriggerPress, "Always", Arg.Any<CancellationToken>());
        await _game.Received().SetAsync(Arg.Is<OppositionPlayer>(p => p.Index == 10), OppositionInstruction.Tackling, "Hard", Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(Winger, "Always")]
    [InlineData(Striker, "None")]
    public async Task An_option_already_held_is_unchanged(int player, string option)
    {
        var edit = (await SetAsync(apply: true, Change(player, new() { TightMarking = option }))).Value;

        Assert.Equal(EditStepStatus.Unchanged, Assert.Single(edit.Steps).Status);
        await _game.DidNotReceiveWithAnyArgs().SetAsync(default!, default, default!);
    }

    [Fact]
    public async Task An_option_the_game_doesnt_keep_fails_and_skips_the_rest()
    {
        _game.SetAsync(default!, default, default!).ReturnsForAnyArgs(new WriteOutcome("Always", "Always"));

        var edit = (await SetAsync(apply: true, Change(Winger, new() { TightMarking = "Never", Tackling = "Easy" }))).Value;

        Assert.Equal([EditStepStatus.Failed, EditStepStatus.Skipped], edit.Steps.Select(step => step.Status));
    }

    [Fact]
    public async Task A_player_who_follows_his_position_is_refused()
    {
        var error = Refusal(await SetAsync(apply: true, Change(Follower, new() { Tackling = "Hard" })));

        Assert.Contains("follows the instructions of his position", error);
    }

    [Fact]
    public async Task A_player_the_opponent_isnt_expected_to_start_is_refused_with_those_who_are()
    {
        Assert.Contains("Winger (101)", Refusal(await SetAsync(apply: false, Change(999, new() { Tackling = "Hard" }))));
    }

    [Fact]
    public async Task Without_a_next_opponent_theres_nobody_to_instruct()
    {
        _game.GetAsync(Arg.Any<CancellationToken>()).Returns(new OppositionInstructions());

        Assert.Contains("no next opponent", Refusal(await SetAsync(apply: false, Change(Winger, new() { Tackling = "Hard" }))));
    }

    [Fact]
    public async Task Unknown_keys_empty_changes_and_repeated_players_are_refused()
    {
        Assert.Contains("Easy", Refusal(await SetAsync(apply: false, Change(Winger, new() { Tackling = "Soft" }))));
        Assert.Contains("at least one instruction", Refusal(await SetAsync(apply: false, Change(Winger, new()))));
        Assert.Contains("at least one player", Refusal(await SetAsync(apply: false)));
        Assert.Contains("2 times", Refusal(await SetAsync(
            apply: false, Change(Winger, new() { Tackling = "Hard" }), Change(Winger, new() { Tackling = "Easy" }))));
    }

    [Fact]
    public async Task A_game_that_cant_be_read_is_unavailable()
    {
        _game.GetAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new GameUnavailableException("closed"));

        Assert.IsType<GameUnavailableError>(Assert.Single((await _service.GetAsync()).Errors));
        Assert.IsType<GameUnavailableError>(Assert.Single((await SetAsync(apply: true, Change(Winger, new() { Tackling = "Hard" }))).Errors));
    }

    private Task<FluentResults.Result<OppositionInstructionsEdit>> SetAsync(bool apply, params OppositionPlayerChange[] changes)
    {
        return _service.SetAsync([.. changes], apply);
    }

    private static OppositionPlayerChange Change(int player, OppositionInstructionSet instructions)
    {
        return new OppositionPlayerChange { PlayerId = player, Instructions = instructions };
    }

    private static string Refusal(FluentResults.Result<OppositionInstructionsEdit> result)
    {
        return string.Join(" ", Assert.IsType<ValidationError>(Assert.Single(result.Errors)).ErrorMessages);
    }
}
