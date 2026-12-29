using McpServer;
using McpServer.Tools;
using NSubstitute;

namespace FootballManager.Tests;

// A match can't be played again: it goes by the user's setting at every stretch.
public class PlayMatchToolTests
{
    [Theory]
    [InlineData(WriteMode.Off)]
    [InlineData(WriteMode.Ask)]
    public async Task Without_the_users_say_so_nothing_is_played(WriteMode mode)
    {
        var api = At("TeamSelection");

        var answer = await PlayAsync(api, mode);

        Assert.Contains("refused", answer);
        Assert.Equal(["?apply=false"], Queries(api));
    }

    [Fact]
    public async Task With_changes_let_through_it_plays_without_asking()
    {
        var api = At("Paused");

        await PlayAsync(api, WriteMode.Auto, untilMinute: 60);

        Assert.Equal(["?apply=false&untilMinute=60", "?apply=true&untilMinute=60"], Queries(api));
    }

    [Fact]
    public async Task A_dry_run_plays_nothing_even_when_changes_are_let_through()
    {
        var api = At("Paused");

        await PlayAsync(api, WriteMode.Auto, apply: false);

        Assert.Equal(["?apply=false"], Queries(api));
    }

    [Fact]
    public async Task At_a_question_of_the_games_own_nothing_is_asked_nor_played()
    {
        var api = At("GameScreen");

        var answer = await PlayAsync(api, WriteMode.Ask);

        Assert.DoesNotContain("refused", answer);
        Assert.Equal(["?apply=false"], Queries(api));
    }

    private static EndpointHandler At(string stage)
    {
        return new EndpointHandler(new() { ["/api/v1/matches/live/play"] = $$"""{ "applied": false, "save": "A save", "stage": "{{stage}}" }""" });
    }

    private static IEnumerable<string> Queries(EndpointHandler api)
    {
        return api.Requests.Select(request => request.RequestUri!.Query);
    }

    private static Task<string> PlayAsync(HttpMessageHandler api, WriteMode mode, int? untilMinute = null, bool apply = true)
    {
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient("FootballManagerApi")
            .Returns(_ => new HttpClient(api, disposeHandler: false) { BaseAddress = new Uri("http://localhost:5120") });

        return PlayMatchTools.PlayMatch(
            Substitute.For<ModelContextProtocol.Server.McpServer>(), factory, new WritePermission(mode), untilMinute, apply);
    }
}
