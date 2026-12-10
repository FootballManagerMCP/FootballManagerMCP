namespace FootballManager.Api.Responses.Matches;

public class MatchDetailResponse
{
    public required MatchSummaryResponse Summary { get; set; }
    public TeamMatchStatsResponse? TeamStats { get; set; }
    public TeamMatchStatsResponse? OpponentStats { get; set; }
    public List<MatchGoalResponse> Goals { get; set; } = [];

    /// <summary>Only sent when someone was sent off.</summary>
    public List<MatchRedCardResponse>? RedCards { get; set; }

    public PenaltyShootoutResponse? PenaltyShootout { get; set; }
    public List<MatchLineupPlayerResponse> Lineup { get; set; } = [];
    public List<MatchSubstitutionResponse> Substitutions { get; set; } = [];

    /// <summary>Only sent when true.</summary>
    public bool? LineupRearranged { get; set; }

    public PlayerOfTheMatchResponse? PlayerOfTheMatch { get; set; }

    /// <summary>Only sent while the game keeps it (the last five matches).</summary>
    public List<string>? Analysis { get; set; }

    /// <summary>
    /// The changes made to the tactic during the match, seen while it was watched being played between tacticWatchedFrom
    /// and tacticWatchedUntil; empty when none were made, not sent for a match that wasn't watched.
    /// </summary>
    public List<TacticalChangeResponse>? TacticalChanges { get; set; }

    public string? TacticWatchedFrom { get; set; }
    public string? TacticWatchedUntil { get; set; }

    /// <summary>The tactic at the first look, at kick-off when watched from it.</summary>
    public MatchTacticResponse? TacticAtStart { get; set; }

    /// <summary>The match split at the user's changes.</summary>
    public List<MatchSpellResponse>? Spells { get; set; }
}
