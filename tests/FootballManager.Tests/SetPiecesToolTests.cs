using McpServer;
using McpServer.Tools;
using NSubstitute;

namespace FootballManager.Tests;

// The wizard replaces every routine: it goes by the user's setting.
public class SetPiecesToolTests
{
    [Theory]
    [InlineData(WriteMode.Off)]
    [InlineData(WriteMode.Ask)]
    public async Task Without_the_users_say_so_nothing_is_replaced(WriteMode mode)
    {
        var api = Api();

        var answer = await SetAsync(api, mode);

        Assert.Contains("refused", answer);
        Assert.Equal(["?apply=false"], Queries(api));
    }

    [Fact]
    public async Task With_changes_let_through_it_replaces_them_without_asking()
    {
        var api = Api();

        await SetAsync(api, WriteMode.Auto);

        Assert.Equal(["?apply=false", "?apply=true"], Queries(api));
    }

    [Fact]
    public async Task A_dry_run_replaces_nothing_even_when_changes_are_let_through()
    {
        var api = Api();

        await SetAsync(api, WriteMode.Auto, apply: false);

        Assert.Equal(["?apply=false"], Queries(api));
    }

    // Refused before the user is asked to confirm something that can't work.
    [Fact]
    public async Task Answers_the_api_refuses_go_no_further()
    {
        var api = new EndpointHandler(new() { ["/api/v1/setpieces"] = null });

        await SetAsync(api, WriteMode.Auto);

        Assert.Equal(["?apply=false"], Queries(api));
    }

    private static EndpointHandler Api()
    {
        return new EndpointHandler(new() { ["/api/v1/setpieces"] = """{ "applied": false, "answers": [] }""" });
    }

    private static IEnumerable<string> Queries(EndpointHandler api)
    {
        return api.Requests.Select(request => request.RequestUri!.Query);
    }

    private static Task<string> SetAsync(HttpMessageHandler api, WriteMode mode, bool apply = true)
    {
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient("FootballManagerApi")
            .Returns(_ => new HttpClient(api, disposeHandler: false) { BaseAddress = new Uri("http://localhost:5120") });

        return SetPiecesTools.SetSetPieces(
            Substitute.For<ModelContextProtocol.Server.McpServer>(), factory, new WritePermission(mode), marking: "Zonal", apply: apply);
    }
}
