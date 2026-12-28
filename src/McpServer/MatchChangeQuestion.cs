using System.Text.Json.Nodes;

namespace McpServer;

// The question the user is asked before their match is changed, from the plan the API made. It stands on its own, for a
// user who hasn't followed the conversation: which match, when, and each change.
public static class MatchChangeQuestion
{
    public static string From(string plan)
    {
        var planned = JsonNode.Parse(plan);
        var clock = Text(planned, "clock");
        var opponent = Text(planned, "opponent");

        var lines = new List<string>
        {
            $"Football Manager: change your match{(opponent is null ? string.Empty : $" against {opponent}")}" +
            $"{(clock is null ? string.Empty : $" ({clock})")}?",
            string.Empty
        };

        lines.AddRange((planned?["steps"]?.AsArray() ?? [])
            .Where(step => Text(step, "status") == "Planned")
            .Select(Line));

        lines.AddRange((planned?["notes"]?.AsArray() ?? []).Select(note => note?.GetValue<string>()).OfType<string>().Prepend(string.Empty));
        return string.Join('\n', lines).TrimEnd();
    }

    private static string Line(JsonNode? step)
    {
        var subject = Text(step, "subject");
        return $"- {Text(step, "action")}{(subject is null ? string.Empty : $" ({subject})")}: {Text(step, "from") ?? "?"} → {Text(step, "to")}";
    }

    private static string? Text(JsonNode? node, string property)
    {
        return node?[property]?.GetValue<string>();
    }
}
