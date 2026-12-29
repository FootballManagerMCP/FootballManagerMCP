using FootballManager.Domain.Matches.Playing;
using FootballManager.Infrastructure.Clients;
using FootballManager.Infrastructure.Constants;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace FootballManager.Tests;

public class MatchPlayBridgeClientTests
{
    public MatchPlayBridgeClientTests()
    {
        SharedMappings.Register();
    }

    // As the game went through them: the button keeps "MatchLoading" for as long as the clock runs.
    [Theory]
    [InlineData("MatchLoading", "KickOff", false, MatchStage.Loading)]
    [InlineData("TeamTalk", "KickOff", false, MatchStage.Break)]
    [InlineData("WarmUp", "KickOff", true, MatchStage.Break)]
    [InlineData("MatchLoading", "FirstHalf", true, MatchStage.Playing)]
    [InlineData("MatchLoading", "FirstHalf", false, MatchStage.Paused)]
    [InlineData("TeamTalk", "HalfTime", false, MatchStage.Break)]
    [InlineData("SecondHalf", "HalfTime", false, MatchStage.Break)]
    [InlineData("MatchLoading", "HalfTime", false, MatchStage.Loading)]
    [InlineData("LeaveMatch", "FullTime", false, MatchStage.FullTime)]
    [InlineData("PenaltyTakers", "FullTime", false, MatchStage.GameScreen)]
    [InlineData("SomethingNew", "HalfTime", false, MatchStage.GameScreen)]
    public void On_the_match_screen_the_stage_goes_by_the_games_keys(string state, string period, bool isPlaying, MatchStage stage)
    {
        Assert.Equal(stage, MatchPlayConstants.StageOnScreen(state, period, isPlaying));
    }

    [Theory]
    [InlineData("Tactics", MatchStage.TeamSelection)]
    [InlineData("SubmitTeam", MatchStage.TeamSelection)]
    [InlineData("MatchLoading", MatchStage.Loading)]
    [InlineData("CanContinue", MatchStage.None)]
    [InlineData("Messages", MatchStage.None)]
    [InlineData(null, MatchStage.None)]
    public void Before_the_match_screen_only_match_day_has_one_to_play(string? state, MatchStage stage)
    {
        Assert.Equal(stage, MatchPlayConstants.StageOffScreen(state));
    }

    // One answer for every read: the button, the match, the user's team and each side's numbers. The user is away.
    [Fact]
    public async Task The_match_is_read_from_the_users_side()
    {
        const string values = """
            { "values": {
                "State": "MatchLoading", "IsPlaying": true, "MatchTime": "63:12", "MatchStatePeriod": "SecondHalf",
                "MatchHomeScore": 2, "MatchAwayScore": 1, "HomeTeam.UniqueId": 7, "HomeTeam.Name": "Rovers",
                "AwayTeam.UniqueId": 9, "AwayTeam.Name": "United", "Team.UniqueId": 9, "Team.Name": "United", "Stats": { "RedCards": 1 }
            } }
            """;

        var standing = await Client(new EndpointHandler(new() { ["/get"] = values })).GetStandingAsync();

        Assert.Equal(
            new MatchStanding
            {
                Stage = MatchStage.Playing, Key = "MatchLoading", IsOnScreen = true, Opponent = "Rovers", Clock = "63:12",
                Period = "SecondHalf", GoalsFor = 1, GoalsAgainst = 2, RedCards = 2
            },
            standing);
    }

    [Fact]
    public async Task The_users_hurt_players_are_counted_and_the_opponents_arent()
    {
        const string values = """
            {
                "values": {
                    "State": "MatchLoading", "IsPlaying": true, "MatchTime": "56:40", "MatchStatePeriod": "SecondHalf",
                    "HomeTeam.UniqueId": 9, "AwayTeam.UniqueId": 7, "Team.UniqueId": 9
                },
                "count": 3,
                "items": [
                    { "values": { "UniqueId": 1, "player.Player.Club.UniqueId": 9, "player.MatchInjuryType": 1 } },
                    { "values": { "UniqueId": 2, "player.Player.Club.UniqueId": 9, "player.MatchInjuryType": 0 } },
                    { "values": { "UniqueId": 3, "player.Player.Club.UniqueId": 7, "player.MatchInjuryType": 1 } }
                ]
            }
            """;

        Assert.Equal(1, (await Client(new EndpointHandler(new() { ["/get"] = values })).GetStandingAsync()).InjuredPlayers);
    }

    [Fact]
    public async Task Pausing_says_what_the_match_does_now()
    {
        var game = new EndpointHandler(new() { ["/match-playback"] = """{ "playingBefore": true, "sent": true, "playing": false }""" });

        Assert.False(await Client(game).SetPlayingAsync(false));

        var request = Assert.Single(game.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Contains("playing=false&confirm=true", request.RequestUri!.Query);
    }

    [Fact]
    public async Task The_team_is_confirmed_on_the_active_tactic()
    {
        var game = new EndpointHandler(new() { ["/event"] = "{}" });

        await Client(game).ConfirmTeamAsync();

        var query = Uri.UnescapeDataString(Assert.Single(game.Requests).RequestUri!.Query);
        Assert.Contains("base=Team.Tactic&ctx=Boolean:true&type=submit&template=none&confirm=true", query);
    }

    private static MatchPlayBridgeClient Client(HttpMessageHandler game)
    {
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(GameBridge.HttpClientName)
            .Returns(_ => new HttpClient(game, disposeHandler: false) { BaseAddress = new Uri("http://localhost:5121") });

        var bridge = new GameBridge(factory, NullLogger<GameBridge>.Instance);
        return new MatchPlayBridgeClient(bridge, new LiveMatchBridgeClient(bridge, null!));
    }
}
