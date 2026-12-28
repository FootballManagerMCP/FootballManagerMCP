using System.ComponentModel;
using System.Net.Http.Json;
using System.Text.Json;
using ModelContextProtocol.Server;

namespace McpServer.Tools;

[McpServerToolType]
public static class SetPiecesTools
{
    [McpServerTool(Name = "get_set_pieces")]
    [Description("Get the user's team's set pieces from the running game: for corners, free kicks and throw-ins, " +
                 "attacking and defending, where the ball goes, who takes it from each side and what every player " +
                 "does, plus the penalty takers in order. Also says who's in charge of the routines, of the players' " +
                 "jobs and of the takers: the user, or a member of staff. All the tactic slots share the same set " +
                 "pieces. Jobs, strategies and deliveries are the game's texts, in its display language. " +
                 "haveBeenCreated is false until the set piece wizard has been run once (see set_set_pieces).")]
    public static async Task<string> GetSetPieces(IHttpClientFactory httpFactory, CancellationToken cancellationToken = default)
    {
        var http = httpFactory.CreateClient("FootballManagerApi");

        var response = await http.GetAsync("/api/v1/setpieces", cancellationToken);
        return await response.ReadContentOrError();
    }

    [McpServerTool(Name = "set_set_pieces")]
    [Description("Draw up the user's team's set pieces by answering the six questions of the game's own set piece " +
                 "wizard, as many times as needed. It replaces every routine, attacking and defending, for all the " +
                 "tactic slots at once: warn the user if they changed any by hand. A question left out gets the " +
                 "staff's recommendation, so a call without answers follows their advice throughout. The game (or the " +
                 "staff in charge) then picks the takers and gives each player a job: choosing those one by one isn't " +
                 "possible here. The team needs a tactic with a full starting eleven (see set_tactic). By default a " +
                 "dry run that only checks the answers. Only call with apply=true when the user has asked for it: the " +
                 "answer then gives the answers used, which of them the staff recommend, and the new set pieces. " +
                 "Whether apply=true goes through is the user's setting, not yours: by default their AI client asks " +
                 "them to confirm each time; they can also turn changes off, or let them through for an agent playing " +
                 "on its own. Refused while a match is being played.")]
    public static async Task<string> SetSetPieces(
        ModelContextProtocol.Server.McpServer server,
        IHttpClientFactory httpFactory,
        WritePermission permission,
        [Description("Where corners and crossed free kicks go: NearPost, Central or FarPost.")]
        string? delivery = null,
        [Description("Which way they bend: Inswinger or Outswinger.")]
        string? cross = null,
        [Description("Players sent forward when attacking: GuardCounter (more stay back), Balanced or StayHigh (more go up).")]
        string? attackingBalance = null,
        [Description("Marking when defending: Zonal, Hybrid or Player.")]
        string? marking = null,
        [Description("Posts guarded when defending: None, NearPost or BothPosts.")]
        string? posts = null,
        [Description("Players kept up when defending: DefendBox (everyone back), Balanced or CounterAttack (more stay up).")]
        string? defensiveBalance = null,
        [Description("False (the default) only checks. True replaces the set pieces in the game.")]
        bool apply = false,
        CancellationToken cancellationToken = default)
    {
        var http = httpFactory.CreateClient("FootballManagerApi");
        var answers = new { delivery, cross, attackingBalance, marking, posts, defensiveBalance };

        var plan = await http.PostAsJsonAsync("/api/v1/setpieces?apply=false", answers, cancellationToken);

        if (!apply || !plan.IsSuccessStatusCode)
        {
            return await plan.ReadContentOrError();
        }

        var refusal = await permission.RefusalAsync(
            new ElicitedConfirmation(server),
            Question([delivery, cross, attackingBalance, marking, posts, defensiveBalance]), cancellationToken);

        if (refusal is not null)
        {
            return JsonSerializer.Serialize(new { applied = false, refused = refusal });
        }

        var changed = await http.PostAsJsonAsync("/api/v1/setpieces?apply=true", answers, cancellationToken);
        return await changed.ReadContentOrError();
    }

    private static string Question(string?[] answers)
    {
        string[] questions = ["Delivery", "Cross", "Attacking balance", "Marking", "Posts", "Defensive balance"];
        var lines = questions.Zip(answers, (question, answer) => $"{question}: {answer ?? "what the staff recommend"}");

        return "Football Manager: replace every set piece routine of your team?\n\n" + string.Join('\n', lines);
    }
}
