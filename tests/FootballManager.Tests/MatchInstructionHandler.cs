using System.Net;
using System.Text;
using System.Web;

namespace FootballManager.Tests;

/// <summary>
/// A match whose tempo is stepped up and down as the plugin does it: over the options in the game's own order, stopping
/// at either end. Keeps the steps sent.
/// </summary>
public sealed class MatchInstructionHandler(int[] order, int held) : HttpMessageHandler
{
    private int _at = Array.IndexOf(order, held);

    public List<string?> Steps { get; } = [];

    // The options as the tactics screen lists them, whatever order the game steps through them in.
    private const string Instructions = """
        [ { "instruction": "Tempo", "teamInstructionId": 4, "options": [
          { "option": "LowerTempo", "id": 1 }, { "option": "StandardTempo", "id": 2 }, { "option": "HigherTempo", "id": 3 },
          { "option": "MuchHigherTempo", "id": 4 } ] } ]
        """;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.RequestUri!.AbsolutePath switch
        {
            "/instructions" => Instructions,
            "/match-instruction" => Step(HttpUtility.ParseQueryString(request.RequestUri.Query)["steps"]),
            _ => $$"""{ "values": { "SelectedTeamInstructionOption": {{order[_at]}} } }"""
        };

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
    }

    private string Step(string? steps)
    {
        Steps.Add(steps);
        var before = order[_at];
        _at = Math.Clamp(_at + int.Parse(steps!), 0, order.Length - 1);
        return $$"""{ "before": {{before}}, "after": {{order[_at]}} }""";
    }
}
