using System.Text.Json;
using FootballManager.Infrastructure.Clients;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace FootballManager.Tests;

public class GameBridgeTests
{
    private readonly RecordingHandler _plugin = new();
    private readonly GameBridge _bridge;

    public GameBridgeTests()
    {
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(GameBridge.HttpClientName).Returns(_ => new HttpClient(_plugin) { BaseAddress = new Uri("http://localhost:5121") });
        _bridge = new GameBridge(factory, NullLogger<GameBridge>.Instance);
    }

    // A web page can't send a custom header to localhost without a CORS check the plugin never answers: writes carry
    // one, so only this client can change the game. HTTP.sys also refuses a POST that doesn't state its length.
    [Fact]
    public async Task Writes_go_as_POST_with_the_plugins_header_and_a_length()
    {
        await _bridge.WriteAsync<JsonElement>("/set?path=X&value=1&confirm=true", CancellationToken.None);

        var request = Assert.Single(_plugin.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("true", request.Headers["X-MCPFM-Write"]);
        Assert.Equal(0, request.ContentLength);
    }

    // A busy game answers some rows before it has built their values: Villa's squad came back with only names.
    [Fact]
    public async Task A_list_left_pending_is_read_once_more()
    {
        var game = new QueuedHandler([], [PendingRow, AnsweredRow]);

        var list = await Bridge(game).GetListAnsweredAsync<JsonElement>(BridgeQuery.FromHuman().List("Players"), CancellationToken.None);

        Assert.Equal(2, game.ListReads);
        Assert.Equal(21, list.Items[0].Values.GetProperty("Appearances").GetInt32());
        Assert.Empty(GameBridge.Unanswered(list));
    }

    [Fact]
    public async Task A_list_fully_answered_is_read_once()
    {
        var game = new QueuedHandler([], [AnsweredRow]);

        await Bridge(game).GetListAnsweredAsync<JsonElement>(BridgeQuery.FromHuman().List("Players"), CancellationToken.None);

        Assert.Equal(1, game.ListReads);
    }

    [Fact]
    public async Task Paths_still_pending_after_the_second_read_are_named()
    {
        var game = new QueuedHandler([], [PendingRow, PendingRow]);

        var list = await Bridge(game).GetListAnsweredAsync<JsonElement>(BridgeQuery.FromHuman().List("Players"), CancellationToken.None);

        Assert.Equal(2, game.ListReads);
        Assert.Equal(["Appearances", "Goals"], GameBridge.Unanswered(list));
    }

    private const string PendingRow = """{ "count": 1, "items": [ { "values": { "Name": "Zion Suzuki" }, "pending": ["Appearances", "Goals"] } ] }""";
    private const string AnsweredRow = """{ "count": 1, "items": [ { "values": { "Name": "Zion Suzuki", "Appearances": 21, "Goals": 0 } } ] }""";

    private static GameBridge Bridge(HttpMessageHandler game)
    {
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(GameBridge.HttpClientName).Returns(_ => new HttpClient(game) { BaseAddress = new Uri("http://localhost:5121") });
        return new GameBridge(factory, NullLogger<GameBridge>.Instance);
    }

    [Fact]
    public async Task Reads_go_as_plain_GETs()
    {
        await _bridge.GetJsonAsync<JsonElement>("/status", CancellationToken.None);

        var request = Assert.Single(_plugin.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.False(request.Headers.ContainsKey("X-MCPFM-Write"));
    }
}
