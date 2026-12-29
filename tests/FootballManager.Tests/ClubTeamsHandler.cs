using System.Net;
using System.Text;
using System.Text.Json;
using System.Web;

namespace FootballManager.Tests;

/// <summary>
/// A game whose club has a first team (id 10: player 1), reserves (id 20: players 2 and 3) and a youth side (id 30:
/// player 4), and whose one competition lists players 1 and 3. Database indexes are the ids plus 100.
/// </summary>
public sealed class ClubTeamsHandler(int? clubId = 5) : HttpMessageHandler
{
    private static readonly Dictionary<string, int[]> Players = new()
    {
        ["Team.Players"] = [1],
        ["Team.Club.Teams[1].Players"] = [2, 3],
        ["Team.Club.Teams[2].Players"] = [4]
    };

    /// <summary>What was asked and sent, as path and query.</summary>
    public List<Uri> Requests { get; } = [];

    public IEnumerable<string> ListsRead => Requests.Select(request => HttpUtility.ParseQueryString(request.Query)["list"]).OfType<string>();

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request.RequestUri!);
        var query = HttpUtility.ParseQueryString(request.RequestUri!.Query);

        object body = request.RequestUri.AbsolutePath switch
        {
            "/squad" => Squad([1]),
            "/enums" => new { },
            "/get" => Read(query["list"]),
            _ => new { }
        };

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json")
        });
    }

    private object Read(string? list)
    {
        return list switch
        {
            null => new { values = new Dictionary<string, object?> { ["Team.UniqueId"] = 10, ["Team.Name"] = "United", ["Club.UniqueId"] = clubId } },
            "Club.Teams" => Items([Team(10, "United"), Team(20, "United II"), Team(30, "United U19")]),
            _ when Players.TryGetValue(list, out var ids) => Squad(ids),
            _ => Items([new { values = new { UniqueId = 7, Name = "The league", RegisteredPlayers = References(1, 3), UnregisteredPlayers = References() } }])
        };
    }

    private static object Squad(int[] ids)
    {
        return Items([.. ids.Select(id => (object)new { source = Reference(id), values = new { UniqueId = id, Name = $"Player {id}" } })]);
    }

    private static object Team(int id, string name) => new { values = new { UniqueId = id, Name = name } };
    private static object Items(object[] items) => new { count = items.Length, items };
    private static object[] References(params int[] ids) => [.. ids.Select(Reference)];
    private static object Reference(int id) => new Dictionary<string, object> { ["$ref"] = "Person", ["index"] = id + 100 };
}
