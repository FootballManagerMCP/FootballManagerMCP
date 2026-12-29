using System.ComponentModel;
using System.Net.Http.Json;
using System.Text.Json;
using ModelContextProtocol.Server;

namespace McpServer.Tools;

[McpServerToolType]
public static class MatchesTools
{
    [McpServerTool(Name = "get_matches")]
    [Description("Get the user's season so far from their running Football Manager 27 save, read live from the game. " +
                 "Returns the record over competitive matches (played, won, drawn, lost, goals and xG for and " +
                 "against), overall and split home/away; every match played in date order; and the next few fixtures. " +
                 "Each match reads from the user's side: date, competition, venue, opponent and their current league " +
                 "position, outcome, goals, xG, possession, shots and shots on target for and against, and the shape " +
                 "the user's team lined up in with the ball (e.g. '4-2-2-2'), which tells which of their tactics was " +
                 "used. Use get_match for one game in depth. Competition names and league positions are in the game's " +
                 "display language. Fails with a 503 when the game isn't running or no save is loaded.")]
    public static async Task<string> GetMatches(
        IHttpClientFactory httpFactory,
        [Description("Also list friendlies among the matches played. They never count in the record.")]
        bool includeFriendlies = false)
    {
        var http = httpFactory.CreateClient("FootballManagerApi");

        var response = await http.GetAsync($"/api/v1/matches?includeFriendlies={includeFriendlies.ToString().ToLowerInvariant()}");
        return await response.ReadContentOrError();
    }

    [McpServerTool(Name = "get_match")]
    [Description("Get one of the user's matches in depth: the summary (as in get_matches), both teams' numbers (xG, " +
                 "possession, shots, chances created, crosses, passes, progressive and final-third passes, PPDA, " +
                 "tackles, headers, offsides, cards, average rating), both sides' goals with minute, scorer and " +
                 "assister (kind 'Penalty' or 'OwnGoal' when it is one; an own goal counts for the side it was scored " +
                 "for, its scorer is the player who put it into his own net), red cards with minute and player, a " +
                 "penalty shoot-out kick by kick, the player of the match, the user's substitutions (minute, who came " +
                 "off and on, the slot's position, injuries), and the user's players who took part: rating, when a " +
                 "substitute came on and when a player went off (injured, or sent off at his red card's minute), cards, " +
                 "position and role in and out of possession, and their numbers (goals, assists, xG, xA, shots, key " +
                 "passes, clear-cut chances, passes, dribbles, crosses, tackles, interceptions, possession won and " +
                 "lost, aerial duels, distance). For the last five matches it also gives 'analysis', the game's own " +
                 "post-match findings (in its display language). The game keeps no record of tactical changes made " +
                 "during a match, but the API watches the user's match while it's played: 'tacticalChanges' lists the " +
                 "changes it saw (setting Mentality, InPossessionFormation, OutOfPossessionFormation, TeamInstruction " +
                 "with its instruction key, or a player's position or role in either phase; from and to as keys or " +
                 "position codes), each with the match clock and period it was seen at, within a minute or so of when " +
                 "it was made, between 'tacticWatchedFrom' and 'tacticWatchedUntil'; an empty list means none were " +
                 "made. Substitutions are among them: PlayerOff (from the position he left) and PlayerOn (to the " +
                 "position he took) at the same clock; a PlayerOff alone is a red card or an injury. 'tacticAtStart' " +
                 "is the tactic at the first look, and 'spells' splits the match at those changes to compare the " +
                 "setups tried: each spell has its clocks and minutes, the changes that opened it, the mentality and " +
                 "formations in force, the score in it and both teams' numbers made in it (counts, xG, possession " +
                 "weighted by the minutes played; percentages and PPDA don't split). A spell under ten minutes joins " +
                 "the next one, its changes opening that one, and a last one that short joins the one before as " +
                 "'lateChanges'. Spells are small samples: weigh them by their minutes. A match without 'tacticalChanges' wasn't watched (the API wasn't running, or the match wasn't " +
                 "played on the match screen): 'lineupRearranged' true then says only that the game moved starters to " +
                 "other slots (a change of shape, or players swapping places), so ask the user what they changed " +
                 "before judging a tactic on its numbers. Positions are those the players started in, and a " +
                 "substitute's those of the player he replaced. Nothing says who replaced whom either: substitutions are paired by minute, " +
                 "and when several were made in the same minute and the slots can't tell them apart they're marked " +
                 "'uncertain' (the players are right, the pairing may not be) and give no position. A substitute who " +
                 "came on and went off again is traced when only one fits, else his minute on is left out. The game " +
                 "doesn't link a player's slots in the two phases either: out-of-possession positions are paired with " +
                 "the starters so that the eleven move least, which matches the tactic's own links. An upcoming match " +
                 "returns just its summary. Roles come as keys (the game's English identifiers, as set_tactic takes " +
                 "them) and names in the game's display language; the name is missing for a player in a position he " +
                 "can't play.")]
    public static async Task<string> GetMatch(
        IHttpClientFactory httpFactory,
        [Description("The match date as yyyy-MM-dd, as get_matches lists it.")]
        string date)
    {
        var http = httpFactory.CreateClient("FootballManagerApi");

        var response = await http.GetAsync($"/api/v1/matches/{Uri.EscapeDataString(date)}");
        return await response.ReadContentOrError();
    }

    [McpServerTool(Name = "get_match_charts")]
    [Description("Get where one of the user's matches was played on the pitch, from the game's Data Hub charts, for both " +
                 "teams ('team' is the user's). 'actionZones': each team's possession in its own defensive, middle and " +
                 "final third, in percent of both teams' possession together, so the six add up to about 100 (a team's " +
                 "three don't add up to its possession figure in get_match). 'players': the eleven who played the most " +
                 "minutes together, with their average position overall, in and out of possession, the passes they made " +
                 "to and received from each other, and their pass completion in percent. 'passLinks': the passing links " +
                 "between those players by squad number, from passer to receiver, strongest first; strength runs from 0 " +
                 "(the weakest link the game draws) to 100 (the team's strongest) and isn't a number of passes, so don't " +
                 "compare it between teams or matches; a pair not listed hardly combined. Coordinates are in percent of " +
                 "the pitch and each team attacks towards y 100: x 0 is its left touchline and 100 its right, y 0 its own " +
                 "goal line. To put both teams on one pitch, turn one round (100 - x, 100 - y). With playerId (from " +
                 "'players', either team, or a substitute's id) it returns that player's heat map instead: overall, in " +
                 "and out of possession, each a grid of 10 rows from the opponent's goal down to his own and 5 columns " +
                 "from his left to his right, every cell its share of the map in percent. The game keeps positions, pass " +
                 "maps and heat maps for the last five matches only: older ones return just the action zones, and a heat " +
                 "map gives a 404, as it does for a player who didn't play. An upcoming match returns just its summary. " +
                 "Fails with a 503 when the game isn't running or no save is loaded.")]
    public static async Task<string> GetMatchCharts(
        IHttpClientFactory httpFactory,
        [Description("The match date as yyyy-MM-dd, as get_matches lists it.")]
        string date,
        [Description("A player's id, to get his heat map instead of the teams' charts.")]
        int? playerId = null)
    {
        var http = httpFactory.CreateClient("FootballManagerApi");
        var player = playerId is null ? string.Empty : $"?playerId={playerId}";

        var response = await http.GetAsync($"/api/v1/matches/{Uri.EscapeDataString(date)}/charts{player}");
        return await response.ReadContentOrError();
    }

    [McpServerTool(Name = "get_live_match")]
    [Description("Get the user's match while it's being played, read live from the game, from the user's side: date, " +
                 "competition, venue, opponent, the period (the game's key: FirstHalf, SecondHalf, ...) and the match " +
                 "clock as the match screen shows it ('49:25'), the score, both teams' numbers so far (xG and " +
                 "non-penalty xG, possession, shots, chances created, crosses, passes, PPDA, tackles, headers, cards, " +
                 "average rating), both sides' goals with minute, scorer and assister (kind 'Penalty' or 'OwnGoal'), " +
                 "both sides' bookings, a penalty shoot-out kick by kick, the user's players who have played (their " +
                 "lineup slot, or hasLeft once substituted, injured or sent off; minuteOn and minuteOff for " +
                 "substitutions; condition as the match goes, 0-100; cards; live rating; goals, xG, " +
                 "key passes, passes, tackles and the rest), the substitutes still on the bench with their condition, " +
                 "the game's one-line summary of who's on top (momentum), and the staff's latest touchline feedback " +
                 "with the change they suggest, if any (e.g. a team instruction to add): the match screen keeps only " +
                 "the last few, so read it as the match goes. It also gives the tactic the match is being played " +
                 "with, as it stands (mentality, formations in and out of possession, team instructions, and each " +
                 "player on the pitch with his position and role in both phases, by keys as set_tactic takes them): " +
                 "the game copies the active slot at kick-off and the changes made during the match go to that copy, " +
                 "so get_tactics doesn't show them. 'tacticalChanges' lists those changes and the substitutions " +
                 "(PlayerOff and PlayerOn), each with the match clock and period it was seen at: the API looks at the " +
                 "match every few seconds from 'tacticWatchedFrom' on. 'spells' splits the match so far at those " +
                 "changes, with the score and both teams' numbers in each, as get_match describes; the last one is " +
                 "ongoing. get_match keeps both after the final whistle. The game plays on while this is " +
                 "read: the clock says when it was. It doesn't give the opponent's shape yet. This only reads: nothing " +
                 "changes in the match. Text is in the game's display " +
                 "language. Fails with a 404 when no match is being played (before kick-off or after the final " +
                 "whistle; use get_match then), and with a 503 when the game isn't running.")]
    public static async Task<string> GetLiveMatch(IHttpClientFactory httpFactory)
    {
        var http = httpFactory.CreateClient("FootballManagerApi");
        var response = await http.GetAsync("/api/v1/matches/live");
        return await response.ReadContentOrError();
    }

    [McpServerTool(Name = "change_match")]
    [Description("Change the user's match while it's being played, as from the touchline: make substitutions, and set the " +
                 "mentality and team instructions. Read get_live_match first: it gives the players on the pitch, the " +
                 "bench, and the mentality and instructions the match is being played with. Anything left out stays as it " +
                 "is. By default this is a dry run: it checks everything and returns the planned steps without changing " +
                 "anything. Show the user the plan, and only call again with apply=true once they have agreed: their AI " +
                 "client then asks them to confirm, unless they set changes to go through on their own. The game plays on " +
                 "meanwhile unless it's paused, as play_match leaves it. The mentality and the instructions take effect at once; an " +
                 "instruction goes through the options between the one it holds and the one asked for, as the match " +
                 "screen steps it. Substitutions are made together at the next stoppage and can't be undone; the game " +
                 "decides how many are left. The substitute takes the position of the player he replaces. Each step " +
                 "comes back as Done, Failed, Skipped after a failure, or Unchanged. The changes last for this match " +
                 "only: the tactic slot stays as it is (set_tactic changes it, between matches). It can't change the " +
                 "formation, positions, roles or player instructions, nor give team talks or shouts. Fails with a 404 " +
                 "when no match is being played, and with a 503 when the game isn't running.")]
    public static async Task<string> ChangeMatch(
        ModelContextProtocol.Server.McpServer server,
        IHttpClientFactory httpFactory,
        WritePermission permission,
        [Description("Mentality key: VeryDefensive, Defensive, Cautious, Balanced, Positive, Attacking or VeryAttacking.")]
        string? mentality = null,
        [Description("Team instruction key to option key, as get_tactic_options lists them, e.g. {\"Tempo\": " +
                     "\"HigherTempo\"}. Instructions not given keep their option.")]
        Dictionary<string, string>? teamInstructions = null,
        [Description("The substitutions to make, together.")]
        List<SubstitutionArgument>? substitutions = null,
        [Description("False (the default) only checks and plans. True changes the match: only once the user has agreed.")]
        bool apply = false,
        CancellationToken cancellationToken = default)
    {
        var http = httpFactory.CreateClient("FootballManagerApi");
        var changes = new { mentality, teamInstructions, substitutions };

        // The dry run, read again just before writing: the user is asked about the match as it stands now.
        var plan = await http.PostAsJsonAsync("/api/v1/matches/live/changes?apply=false", changes, cancellationToken);

        if (!apply || !plan.IsSuccessStatusCode)
        {
            return await plan.ReadContentOrError();
        }

        var refusal = await permission.RefusalAsync(
            new ElicitedConfirmation(server),
            MatchChangeQuestion.From(await plan.Content.ReadAsStringAsync(cancellationToken)),
            cancellationToken);

        if (refusal is not null)
        {
            return JsonSerializer.Serialize(new { applied = false, refused = refusal });
        }

        var made = await http.PostAsJsonAsync("/api/v1/matches/live/changes?apply=true", changes, cancellationToken);
        return await made.ReadContentOrError();
    }
}
