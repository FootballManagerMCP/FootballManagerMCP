using FootballManager.Application.Interfaces;
using FootballManager.Domain.Scouting;
using FootballManager.Infrastructure.Clients;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace FootballManager.Tests;

public class ScoutingPlayerLookupTests
{
    [Fact]
    public async Task Finding_a_player_stops_before_reading_the_remaining_focus_lists()
    {
        const int playerId = 123;
        using var handler = new EndpointHandler(new()
        {
            ["/get"] = """{ "count": 1, "items": [{ "values": { "UniqueId": 123, "Name": "Alex" } }] }"""
        });
        using var http = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5121") };
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(GameBridge.HttpClientName).Returns(http);
        var bridge = new GameBridge(factory, NullLogger<GameBridge>.Instance);
        var scouting = Substitute.For<IScoutingGameClient>();
        scouting.GetFocusesAsync().Returns(
            Enumerable.Range(1, 10).Select(id => new RecruitmentFocus { Id = id, Name = $"Focus {id}" }).ToList());
        var database = new DatabaseSearchBridgeClient(bridge, new SearchedRecords());
        var competitions = new CompetitionPlaces();
        var teams = new TeamsBridgeClient(bridge, new GameVocabulary(bridge), database, competitions);
        var editor = new ScoutingEditorBridgeClient(bridge, scouting, new RemovedFocusLog(), new SearchPositions(), database, teams, competitions);

        var player = await editor.FindPlayerAsync(playerId);

        Assert.NotNull(player);
        Assert.Equal(playerId, player.Id);
        Assert.Equal(3, handler.Requests.Count);
    }
}
