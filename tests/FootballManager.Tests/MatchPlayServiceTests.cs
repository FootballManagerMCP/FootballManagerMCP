using FluentResults;
using FootballManager.Application.ResultErrors;
using FootballManager.Application.Services;
using FootballManager.Domain.Matches;
using FootballManager.Domain.Matches.Playing;
using NSubstitute;

namespace FootballManager.Tests;

// A match can't be played again: it's never left running, whatever ends the call.
public class MatchPlayServiceTests
{
    private static readonly MatchPacing Quick = new()
    {
        Poll = TimeSpan.FromMilliseconds(1),
        Reaction = TimeSpan.FromMilliseconds(200),
        Loading = TimeSpan.FromSeconds(5),
        Call = TimeSpan.FromSeconds(20)
    };

    private readonly IMatchesService _matches = Substitute.For<IMatchesService>();

    public MatchPlayServiceTests()
    {
        _matches.GetLiveMatchAsync().ReturnsForAnyArgs(Result.Ok(new LiveMatch { Opponent = "Rovers" }));
    }

    [Fact]
    public async Task A_dry_run_says_where_the_match_stands_and_presses_nothing()
    {
        var game = new PlayableMatch();

        var played = await PlayAsync(game, apply: false);

        Assert.Equal((false, null, MatchStage.TeamSelection, "A save"), (played.Applied, played.StoppedBy, played.Standing.Stage, played.Save));
        Assert.Null(played.Match);
        Assert.Empty(game.Pressed);
    }

    [Fact]
    public async Task Without_a_match_to_play_there_is_none_to_find()
    {
        var result = await Service(PlayableMatch.At("CanContinue", onScreen: false)).PlayAsync(null, apply: true);

        Assert.IsType<EntityDoesNotExistError>(Assert.Single(result.Errors));
    }

    [Fact]
    public async Task On_match_day_it_confirms_the_team_kicks_off_and_pauses_at_the_first_check()
    {
        var game = new PlayableMatch();

        var played = await PlayAsync(game);

        Assert.Equal(["Tactics", "Confirm", "TeamTalk", "TunnelInterview", "StepOntoThePitch", "Play", "Pause"], game.Pressed);
        Assert.Equal((MatchStop.Minute, MatchStage.Paused, "15:00"), (played.StoppedBy, played.Standing.Stage, played.Standing.Clock));
        Assert.Equal("Rovers", played.Match!.Opponent);
        Assert.False(game.IsRunning);
    }

    [Fact]
    public async Task A_team_the_game_doesnt_take_is_said_to_need_putting_right()
    {
        var game = new PlayableMatch { TakesTheTeam = false };

        var result = await Service(game).PlayAsync(null, apply: true);

        Assert.Contains("set_tactic", Assert.Single(Assert.IsType<ValidationError>(Assert.Single(result.Errors)).ErrorMessages));
        Assert.Single(game.Pressed, "Confirm");
    }

    [Fact]
    public async Task A_goal_for_either_side_stops_the_match()
    {
        var ours = await PlayAsync(PlayableMatch.InPlay(15).WithGoalFor(19));
        var theirs = await PlayAsync(PlayableMatch.InPlay(15).WithGoalAgainst(22));

        Assert.Equal((MatchStop.ScoreChanged, "19:00", 1, 0), (ours.StoppedBy, ours.Standing.Clock, ours.Standing.GoalsFor, ours.Standing.GoalsAgainst));
        Assert.Equal((MatchStop.ScoreChanged, "22:00", 0, 1), (theirs.StoppedBy, theirs.Standing.Clock, theirs.Standing.GoalsFor, theirs.Standing.GoalsAgainst));
        Assert.Equal(MatchStage.Paused, ours.Standing.Stage);
    }

    [Fact]
    public async Task A_sending_off_stops_the_match()
    {
        var game = PlayableMatch.InPlay(60, "SecondHalf").WithRedCard(63);

        var played = await PlayAsync(game);

        Assert.Equal((MatchStop.RedCard, "63:00", false), (played.StoppedBy, played.Standing.Clock, game.IsRunning));
    }

    // The game plays on with a hurt player on the pitch: seen in a friendly, four minutes of it before the next check.
    [Fact]
    public async Task A_player_hurt_stops_the_match_once()
    {
        var game = PlayableMatch.InPlay(45, "SecondHalf").WithInjury(56);

        var hurt = await PlayAsync(game);
        var on = await PlayAsync(game);

        Assert.Equal((MatchStop.PlayerInjured, MatchStage.Paused, "56:00"), (hurt.StoppedBy, hurt.Standing.Stage, hurt.Standing.Clock));
        Assert.Equal((MatchStop.Minute, "70:00"), (on.StoppedBy, on.Standing.Clock));
    }

    // The match can't be played on by its play button then: only closing the screen the game opened lets it go on.
    [Fact]
    public async Task A_match_held_for_a_replacement_goes_on_once_the_games_screen_is_closed()
    {
        var game = PlayableMatch.InPlay(60, "SecondHalf").WithReplacementNeeded(63);

        var held = await PlayAsync(game);
        var on = await PlayAsync(game);

        Assert.Equal((MatchStop.PlayerInjured, "63:00"), (held.StoppedBy, held.Standing.Clock));
        Assert.Equal((MatchStop.Minute, "75:00"), (on.StoppedBy, on.Standing.Clock));
        Assert.Equal(["Play", "Close tactics", "Play", "Pause"], game.Pressed);
    }

    [Fact]
    public async Task A_match_the_game_stops_by_itself_is_interrupted()
    {
        var game = PlayableMatch.InPlay(15).WithStoppage(21);

        var played = await PlayAsync(game);

        Assert.Equal((MatchStop.Interrupted, MatchStage.Paused, "21:00"), (played.StoppedBy, played.Standing.Stage, played.Standing.Clock));
        Assert.Equal(["Play"], game.Pressed);
    }

    [Fact]
    public async Task There_is_no_check_just_before_half_time()
    {
        var game = PlayableMatch.InPlay(30);

        var played = await PlayAsync(game);

        Assert.Equal((MatchStop.Break, MatchStage.Break, "HalfTime"), (played.StoppedBy, played.Standing.Stage, played.Standing.Period));
        Assert.Equal(["Play"], game.Pressed);
    }

    [Fact]
    public async Task After_half_time_the_second_half_is_played_to_its_first_check()
    {
        var game = PlayableMatch.At("TeamTalk", "HalfTime", 45);

        var played = await PlayAsync(game);

        Assert.Equal(["TeamTalk", "SecondHalf", "Play", "Pause"], game.Pressed);
        Assert.Equal((MatchStop.Minute, "60:00"), (played.StoppedBy, played.Standing.Clock));
    }

    [Fact]
    public async Task The_final_whistle_stops_it_and_one_more_call_leaves_the_match()
    {
        var game = PlayableMatch.InPlay(75, "SecondHalf");

        var over = await PlayAsync(game);
        var left = await PlayAsync(game);

        Assert.Equal((MatchStop.FullTime, MatchStage.FullTime), (over.StoppedBy, over.Standing.Stage));
        Assert.Equal((MatchStop.LeftMatch, MatchStage.None, "CanContinue"), (left.StoppedBy, left.Standing.Stage, left.Standing.Key));
        Assert.Null(left.Match);
        Assert.Equal(["Play", "LeaveMatch"], game.Pressed);
    }

    [Fact]
    public async Task It_plays_until_the_minute_asked_for()
    {
        var played = await PlayAsync(PlayableMatch.InPlay(60, "SecondHalf"), untilMinute: 67);

        Assert.Equal((MatchStop.Minute, "67:00"), (played.StoppedBy, played.Standing.Clock));
    }

    [Fact]
    public async Task A_minute_already_played_is_refused()
    {
        var game = PlayableMatch.InPlay(60, "SecondHalf");

        var result = await Service(game).PlayAsync(60, apply: true);

        Assert.Equal("untilMinute", Assert.IsType<ValidationError>(Assert.Single(result.Errors)).PropertyName);
        Assert.Empty(game.Pressed);
    }

    [Fact]
    public async Task A_question_only_the_user_can_answer_is_left_alone()
    {
        var game = PlayableMatch.At("PenaltyTakers", "FullTime", 120);

        var played = await PlayAsync(game);

        Assert.Equal((false, MatchStage.GameScreen, "PenaltyTakers"), (played.Applied, played.Standing.Stage, played.Standing.Key));
        Assert.Empty(game.Pressed);
    }

    [Fact]
    public async Task A_call_out_of_time_pauses_the_match()
    {
        var game = PlayableMatch.InPlay(60, "SecondHalf");

        var played = await PlayAsync(game, pacing: Quick with { Call = TimeSpan.Zero });

        Assert.Equal((MatchStop.TimeLimit, MatchStage.Paused, false), (played.StoppedBy, played.Standing.Stage, game.IsRunning));
    }

    [Fact]
    public async Task A_call_given_up_pauses_the_match()
    {
        using var given = new CancellationTokenSource();
        var game = PlayableMatch.InPlay(45, "SecondHalf");
        var call = Service(game, Quick with { Poll = TimeSpan.FromMilliseconds(20) }).PlayAsync(null, apply: true, given.Token);

        given.CancelAfter(60);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => call);
        Assert.Equal(["Play", "Pause"], game.Pressed);
    }

    [Fact]
    public async Task A_match_that_cant_be_followed_any_more_is_paused()
    {
        var game = PlayableMatch.InPlay(15, silentFrom: 4);

        var result = await Service(game).PlayAsync(null, apply: true);

        Assert.IsType<ValidationError>(Assert.Single(result.Errors));
        Assert.Equal(["Play", "Pause"], game.Pressed);
    }

    [Theory]
    [InlineData(0, "FirstHalf", 15)]
    [InlineData(10, "FirstHalf", 25)]
    [InlineData(12.9, "FirstHalf", 25)]
    [InlineData(15.3, "FirstHalf", 30)]
    [InlineData(30.2, "FirstHalf", null)]
    [InlineData(45, "SecondHalf", 60)]
    [InlineData(71.05, "SecondHalf", 85)]
    [InlineData(75.1, "SecondHalf", null)]
    [InlineData(90, "ExtraTimeFirstHalf", 105)]
    public void A_check_comes_a_quarter_of_an_hour_after_the_last_look_at_the_latest(double minute, string period, int? next)
    {
        Assert.Equal(next, MatchChecks.NextAfter(minute, period));
    }

    private MatchPlayService Service(PlayableMatch game, MatchPacing? pacing = null)
    {
        return new MatchPlayService(game, game, _matches, pacing ?? Quick);
    }

    private async Task<PlayedMatch> PlayAsync(PlayableMatch game, int? untilMinute = null, bool apply = true, MatchPacing? pacing = null)
    {
        return (await Service(game, pacing).PlayAsync(untilMinute, apply)).Value;
    }
}
