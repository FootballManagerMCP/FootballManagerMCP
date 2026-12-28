using McpServer;
using McpServer.Tools;
using NSubstitute;

namespace FootballManager.Tests;

// Continue can't be undone: it goes by the user's setting, whatever the game stands at.
public class ContinueToolTests
{
    [Theory]
    [InlineData("Advance")]
    [InlineData("OpenMessages")]
    [InlineData("Wait")]
    public async Task With_changes_off_nothing_is_pressed(string next)
    {
        var api = Api(next);

        var answer = await ContinueAsync(api, WriteMode.Off);

        Assert.Contains("refused", answer);
        Assert.Equal(["?apply=false"], Queries(api));
    }

    // A client that can't show the question can't have a yes.
    [Theory]
    [InlineData("Advance")]
    [InlineData("OpenMessages")]
    [InlineData("Wait")]
    public async Task By_default_nothing_is_pressed_without_the_users_yes(string next)
    {
        var api = Api(next);

        var answer = await ContinueAsync(api, WriteMode.Ask);

        Assert.Contains("refused", answer);
        Assert.Equal(["?apply=false"], Queries(api));
    }

    [Fact]
    public async Task With_changes_let_through_it_presses_without_asking()
    {
        var api = Api("Advance");

        await ContinueAsync(api, WriteMode.Auto);

        Assert.Equal(["?apply=false", "?apply=true"], Queries(api));
    }

    [Theory]
    [InlineData("AnswerMessage")]
    [InlineData("GameScreen")]
    public async Task Where_the_game_has_stopped_it_only_says_so(string next)
    {
        var api = Api(next);

        var answer = await ContinueAsync(api, WriteMode.Auto);

        Assert.Contains(next, answer);
        Assert.Equal(["?apply=false"], Queries(api));
    }

    [Fact]
    public async Task A_dry_run_presses_nothing_even_when_changes_are_let_through()
    {
        var api = Api("Advance");

        await ContinueAsync(api, WriteMode.Auto, apply: false);

        Assert.Equal(["?apply=false"], Queries(api));
    }

    private static EndpointHandler Api(string next)
    {
        return new EndpointHandler(new()
        {
            ["/api/v1/continue"] = $$"""{ "applied": false, "save": "A save", "date": "2026-07-14", "next": "{{next}}" }"""
        });
    }

    private static IEnumerable<string> Queries(EndpointHandler api)
    {
        return api.Requests.Select(request => request.RequestUri!.Query);
    }

    private static Task<string> ContinueAsync(HttpMessageHandler api, WriteMode mode, bool apply = true)
    {
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient("FootballManagerApi")
            .Returns(_ => new HttpClient(api, disposeHandler: false) { BaseAddress = new Uri("http://localhost:5120") });

        return ContinueTools.ContinueGame(
            Substitute.For<ModelContextProtocol.Server.McpServer>(), factory, new WritePermission(mode), apply);
    }
}
