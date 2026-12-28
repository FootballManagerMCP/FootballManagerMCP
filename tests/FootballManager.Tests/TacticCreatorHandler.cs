using System.Net;
using System.Text;
using System.Text.Json;
using System.Web;
using FootballManager.Infrastructure.Constants;

namespace FootballManager.Tests;

/// <summary>
/// A game whose tactic creator works as the real one does: a choice per stage, and the new tactic in the first empty
/// slot once confirmed. Keeps the writes sent, in order.
/// </summary>
public sealed class TacticCreatorHandler(int tactics = 0, int stage = 0, bool takesChoices = true) : HttpMessageHandler
{
    private int _tactics = tactics;
    private int _active = tactics - 1;
    private int _stage = stage;

    public List<string> Writes { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var query = HttpUtility.ParseQueryString(request.RequestUri!.Query);

        var body = request.RequestUri.AbsolutePath switch
        {
            "/enums" => Enums(),
            "/set" => Choose(query),
            "/native" => Press(query["event"]!),
            _ => State()
        };

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
    }

    private static string Enums()
    {
        var enums = TacticConstants.Enums.ToDictionary(type => type, _ => new Dictionary<string, long>());
        enums[TacticConstants.StylesEnum]["Gegenpress"] = 1;
        enums[TacticConstants.FormationsEnum]["Formation4231DMWide"] = 29;
        enums[TacticConstants.FormationsEnum]["Formation44112DM"] = 33;
        return JsonSerializer.Serialize(enums);
    }

    private string Choose(System.Collections.Specialized.NameValueCollection query)
    {
        var phase = query.GetValues("ctx")!.FirstOrDefault(context => context.StartsWith("InPossession:", StringComparison.Ordinal));
        Writes.Add(string.Join(' ', new[] { query["path"], phase, query["value"] }.OfType<string>()));
        return $$"""{ "before": null, "after": {{(takesChoices ? query["value"] : "null")}} }""";
    }

    private string Press(string buttonEvent)
    {
        Writes.Add(buttonEvent);

        switch (buttonEvent)
        {
            case TacticConstants.CreatorNextEvent:
                _stage++;
                break;
            case TacticConstants.CreatorBackEvent:
                _stage--;
                break;
            case TacticConstants.CreatorConfirmEvent when _stage == 2:
                _active = _tactics++;
                _stage = 0;
                break;
        }

        return "{}";
    }

    private string State()
    {
        return JsonSerializer.Serialize(new
        {
            values = new Dictionary<string, object>
            {
                [TacticConstants.CurrentSlot] = _active,
                [TacticConstants.Slot1Valid] = _tactics > 0,
                [TacticConstants.Slot2Valid] = _tactics > 1,
                [TacticConstants.Slot3Valid] = _tactics > 2,
                [TacticConstants.CreatorStage] = _stage
            }
        });
    }
}
