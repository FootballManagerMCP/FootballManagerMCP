using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Server;

namespace McpServer.Tools;

[McpServerToolType]
public static class PlayMatchTools
{
    // Where there's nothing to play on from, as the API names it: only the user can answer the game's own screen.
    private const string GameScreen = "GameScreen";

    [McpServerTool(Name = "play_match")]
    [Description("Play the user's match, one stretch per call: the game plays up to the next check and is paused there, so " +
                 "nothing happens while you think. The first call, on match day, confirms the team and kicks off (it says no " +
                 "team talk); set the tactic, the eleven and the bench with set_tactic before it. A check comes every 15 " +
                 "minutes, or at untilMinute, and at once when the score changes, a player is sent off, one of the " +
                 "user's is hurt (isInjured: he stays on until you take him off, or the match is held when he can't go on; " +
                 "replace him before you play on), the game stops the match, or a period ends. At every check: read 'match' (the same as get_live_match: score, " +
                 "both teams' numbers, each player's condition and rating, the staff's feedback); decide whether anything " +
                 "has to change, and why; make the changes with change_match, which works while the match is paused; then " +
                 "call this again to play on. After half-time it starts the next period. At full time it stops, and one " +
                 "more call leaves the match: go on with continue_game, and get_match for the numbers. 'stoppedBy' says " +
                 "why it stopped: Minute, ScoreChanged, RedCard, PlayerInjured, Interrupted, Break, FullTime, LeftMatch, TimeLimit (the " +
                 "call ran out of time: call again) or GameScreen (the game asks something only the user can answer, " +
                 "named by 'state'). Shorten the stretches with untilMinute when it's close or after a change, to see its " +
                 "effect. By default a dry run that only says where the match stands. A match can't be played again, and " +
                 "this doesn't save the game. Only call with apply=true when the user has asked you to play the match. " +
                 "Whether apply=true plays is the user's setting, not yours: by default their AI client asks them to " +
                 "confirm each time; they can also turn changes off, or let them through for an agent playing on its own. " +
                 "Fails with a 404 when there's no match to play (see continue_game, which stops at Tactics on match " +
                 "day), and with a 503 when the game isn't running.")]
    public static async Task<string> PlayMatch(
        ModelContextProtocol.Server.McpServer server,
        IHttpClientFactory httpFactory,
        WritePermission permission,
        [Description("The match minute to stop at, e.g. 60. Left out: a quarter of an hour on, at most. The match stops at " +
                     "whatever comes first, so half-time comes before 60.")]
        int? untilMinute = null,
        [Description("False (the default) only says where the match stands. True plays it.")]
        bool apply = false,
        CancellationToken cancellationToken = default)
    {
        var http = httpFactory.CreateClient("FootballManagerApi");
        var until = untilMinute is { } minute ? string.Create(CultureInfo.InvariantCulture, $"&untilMinute={minute}") : "";

        var plan = await http.PostAsync($"/api/v1/matches/live/play?apply=false{until}", null, cancellationToken);

        if (!apply || !plan.IsSuccessStatusCode)
        {
            return await plan.ReadContentOrError();
        }

        var match = JsonNode.Parse(await plan.Content.ReadAsStringAsync(cancellationToken));

        if (match?["stage"]?.GetValue<string>() == GameScreen)
        {
            return await plan.ReadContentOrError();
        }

        var refusal = await permission.RefusalAsync(new ElicitedConfirmation(server), Question(match), cancellationToken);

        if (refusal is not null)
        {
            return JsonSerializer.Serialize(new { applied = false, refused = refusal });
        }

        var played = await http.PostAsync($"/api/v1/matches/live/play?apply=true{until}", null, cancellationToken);
        return await played.ReadContentOrError();
    }

    private static string Question(JsonNode? match)
    {
        var save = match?["save"]?.GetValue<string>();
        var clock = match?["clock"]?.GetValue<string>();

        var step = match?["stage"]?.GetValue<string>() switch
        {
            "TeamSelection" => "confirm your team and kick off your match",
            "FullTime" => "leave your match, which is over",
            _ => $"play your match on from {clock}"
        };

        return $"Football Manager: {step}, in the save \"{save}\"?\n\n" +
               "It plays up to the next check and pauses there. A match can't be played again.";
    }
}
