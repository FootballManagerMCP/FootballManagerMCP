using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Server;

namespace McpServer.Tools;

[McpServerToolType]
public static class ContinueTools
{
    // The steps the button is never pressed at, as the API names them: there's nothing to agree to. Any other may press
    // it, also a game still processing, whose messages are opened once it's done.
    private static readonly string[] StoppedSteps = ["AnswerMessage", "GameScreen"];

    [McpServerTool(Name = "continue_game")]
    [Description("Press Continue in the running game, one step per call. With unread messages, the step opens them all " +
                 "and returns them, and time doesn't move yet; otherwise the game moves on in time (some hours, a day " +
                 "or more) until something happens, and the messages that arrive are opened and returned. The answer " +
                 "gives the save, the in-game date and what comes next: Advance (call again to move on), OpenMessages, " +
                 "AnswerMessage (the game won't move on until a message is answered: mustAnswer lists them, see " +
                 "answer_message), Wait (still processing: call again later) or GameScreen (the game has gone to one of " +
                 "its own screens, named by state: at Tactics or SubmitTeam it's match day, and play_match goes on; " +
                 "from the others the user does, in the game). It never presses at AnswerMessage or GameScreen, so it doesn't start or play a match. Before " +
                 "moving on, deal with what the messages ask, and set the tactic and lineup ahead of a match: a " +
                 "message flagged mustReply (a bid for a player, say) doesn't always hold the game. By " +
                 "default a dry run that only says where the game stands. Time can't be turned back, and this doesn't " +
                 "save the game. Only call with apply=true when the user has asked you to move the game on. Whether " +
                 "apply=true presses is the user's setting, not yours: by default their AI client asks them to confirm " +
                 "each time; they can also turn changes off, or let them through for an agent playing on its own.")]
    public static async Task<string> ContinueGame(
        ModelContextProtocol.Server.McpServer server,
        IHttpClientFactory httpFactory,
        WritePermission permission,
        [Description("False (the default) only says where the game stands. True presses Continue.")]
        bool apply = false,
        CancellationToken cancellationToken = default)
    {
        var http = httpFactory.CreateClient("FootballManagerApi");

        var plan = await http.PostAsync("/api/v1/continue?apply=false", null, cancellationToken);

        if (!apply || !plan.IsSuccessStatusCode)
        {
            return await plan.ReadContentOrError();
        }

        var state = JsonNode.Parse(await plan.Content.ReadAsStringAsync(cancellationToken));

        if (StoppedSteps.Contains(state?["next"]?.GetValue<string>()))
        {
            return await plan.ReadContentOrError();
        }

        var refusal = await permission.RefusalAsync(new ElicitedConfirmation(server), Question(state), cancellationToken);

        if (refusal is not null)
        {
            return JsonSerializer.Serialize(new { applied = false, refused = refusal });
        }

        var continued = await http.PostAsync("/api/v1/continue?apply=true", null, cancellationToken);
        return await continued.ReadContentOrError();
    }

    private static string Question(JsonNode? state)
    {
        var save = state?["save"]?.GetValue<string>();
        var date = state?["date"]?.GetValue<string>();

        return $"Football Manager: press Continue in the save \"{save}\", now on {date}?\n\n" +
               "It opens your unread messages, or moves the game on in time, which can't be undone.";
    }
}
