using System.Text.Json;
using System.Web;
using FootballManager.Application.Exceptions;
using FootballManager.Domain.SetPieces;
using FootballManager.Infrastructure.Clients;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace FootballManager.Tests;

// The tables as a running game gave them for a corner: the groups of jobs start with the taker's, which is locked.
public class SetPieceOrdersBridgeClientTests
{
    private const string Groups = """
        { "values": { "CurrentSetPieceRoutine.PrioritySetPieces": [
            { "SetPieceCategoryType": -1, "Index": -1, "Name": "Corner Taker", "Players": [], "IsLocked": true },
            { "SetPieceCategoryType": 4, "Index": 0, "Name": "Aerial Threats", "Players": [{ "$ref": "Person", "index": 12 }, { "$ref": "Person", "index": 11 }], "IsLocked": false },
            { "SetPieceCategoryType": 5, "Index": 1, "Name": "Recovery Defenders", "Players": [], "IsLocked": false } ],
          "SetPieceTakerDataForSide.SetPieceTakerList": [
            { "SetPieceType": 5, "SetPieceSide": 0, "Index": 0, "player": { "$ref": "Person", "index": 11 } },
            { "SetPieceType": 5, "SetPieceSide": 0, "Index": 1, "player": { "$ref": "Person", "index": 99 } } ] } }
        """;

    private const string GroupsMoved = """
        { "values": { "CurrentSetPieceRoutine.PrioritySetPieces": [
            { "SetPieceCategoryType": -1, "Name": "Corner Taker", "IsLocked": true },
            { "SetPieceCategoryType": 5, "Name": "Recovery Defenders", "IsLocked": false },
            { "SetPieceCategoryType": 4, "Name": "Aerial Threats", "IsLocked": false } ] } }
        """;

    private const string Squad = """
        { "count": 2, "items": [
            { "source": { "$ref": "Person", "index": 11 }, "values": { "UniqueId": 501, "Name": "One" } },
            { "source": { "$ref": "Person", "index": 12 }, "values": { "UniqueId": 502, "Name": "Two" } } ] }
        """;

    [Fact]
    public async Task Rows_become_entries_with_ids_and_names_without_the_locked_group()
    {
        var orders = await Client(new GameHandler(_ => Groups)).GetAsync(SetPieceType.Corner);

        Assert.Equal([(4, "Aerial Threats"), (5, "Recovery Defenders")], orders.JobGroups.Select(group => (group.Id!.Value, group.Name!)));
        Assert.Equal(["Two", "One"], orders.JobGroups[0].Players);
        Assert.Equal([(501, "One"), (null, "#99")], orders.LeftFootedTakers.Select(taker => (taker.Id, taker.Name!)));
    }

    [Fact]
    public async Task A_group_moves_to_its_place_in_the_table_which_counts_the_locked_one()
    {
        var game = new GameHandler(sent => sent ? GroupsMoved : Groups);

        var now = await Client(game).MoveUpAsync(SetPieceType.Corner, SetPieceOrder.JobGroups, new() { Key = 5 });

        Assert.Equal([5, 4], now.Select(group => group.Key));
        Assert.Equal("EventFmxSetPieceCategoryPriorityMove", game.Sent!["event"]);
        var data = JsonDocument.Parse(game.Sent["data"]!).RootElement;
        Assert.Equal("@CurrentSetPieceRoutine.PrioritySetPieces[2]", data.GetProperty("Element").GetString());
        Assert.Equal(1, data.GetProperty("ElementIndex").GetInt32());
    }

    [Theory]
    [InlineData(SetPieceOrder.LeftFootedTakers, 0)]
    [InlineData(SetPieceOrder.RightFootedTakers, 1)]
    public async Task A_taker_moves_among_those_of_his_foot(SetPieceOrder order, int side)
    {
        var moved = Groups.Replace("\"index\": 11 } },", "\"index\": 99 } },").Replace("\"index\": 99 } } ]", "\"index\": 11 } } ]");
        var game = new GameHandler(sent => sent ? moved : Groups);

        var now = await Client(game).MoveUpAsync(SetPieceType.WideFreeKick, order, new() { Key = 99 });

        Assert.Equal([99, 11], now.Select(taker => taker.Key));
        Assert.Equal("EventFmxSetPieceTakerMove", game.Sent!["event"]);
        Assert.Equal(
            ["Boolean:true", "SetPieceType:3", "SetPieceScenario:1", $"SetPiecePitchSide:{side}"], game.Sent.GetValues("ctx")!);
    }

    [Fact]
    public async Task Nothing_moves_past_the_locked_group()
    {
        var game = new GameHandler(_ => Groups);

        await Assert.ThrowsAsync<GameRejectedException>(
            () => Client(game).MoveUpAsync(SetPieceType.Corner, SetPieceOrder.JobGroups, new() { Key = 4 }));
        Assert.Null(game.Sent);
    }

    private static SetPieceOrdersBridgeClient Client(HttpMessageHandler game)
    {
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(GameBridge.HttpClientName)
            .Returns(_ => new HttpClient(game, disposeHandler: false) { BaseAddress = new Uri("http://localhost:5121") });

        return new SetPieceOrdersBridgeClient(new GameBridge(factory, NullLogger<GameBridge>.Instance));
    }

    // Answers with one table until an event is sent, and with another from then on, holding only the path asked for.
    private sealed class GameHandler(Func<bool, string> tables) : HttpMessageHandler
    {
        public System.Collections.Specialized.NameValueCollection? Sent { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var query = HttpUtility.ParseQueryString(request.RequestUri!.Query);
            var body = "{}";

            switch (request.RequestUri.AbsolutePath)
            {
                case "/native":
                    Sent = query;
                    break;
                case "/squad":
                    body = Squad;
                    break;
                case "/get" when query["base"] == "Team.Tactic.SetPiece":
                    var values = JsonDocument.Parse(tables(Sent is not null)).RootElement.GetProperty("values");
                    var asked = query["props"]!.Split(',');
                    body = JsonSerializer.Serialize(new
                    {
                        values = values.EnumerateObject().Where(value => asked.Contains(value.Name)).ToDictionary(value => value.Name, value => value.Value)
                    });
                    break;
            }

            return Task.FromResult(new HttpResponseMessage { Content = new StringContent(body) });
        }
    }
}
