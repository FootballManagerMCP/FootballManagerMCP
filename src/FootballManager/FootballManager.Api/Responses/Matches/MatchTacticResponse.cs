namespace FootballManager.Api.Responses.Matches;

/// <summary>The tactic a match is being played with, by keys as set_tactic takes them.</summary>
public class MatchTacticResponse
{
    public string? Mentality { get; set; }
    public string? InPossessionFormation { get; set; }
    public string? OutOfPossessionFormation { get; set; }

    /// <summary>Each team instruction's option, by instruction.</summary>
    public Dictionary<string, string?> TeamInstructions { get; set; } = [];

    /// <summary>The players on the pitch; not sent when the game left the lineup unanswered.</summary>
    public List<MatchTacticPlayerResponse>? Players { get; set; }
}
