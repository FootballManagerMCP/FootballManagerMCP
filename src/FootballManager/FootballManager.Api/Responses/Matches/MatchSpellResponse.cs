namespace FootballManager.Api.Responses.Matches;

/// <summary>A stretch of a watched match between the user's changes, with the score and both teams' numbers in it.</summary>
public class MatchSpellResponse
{
    public string? From { get; set; }
    public string? To { get; set; }

    /// <summary>Match minutes played in it.</summary>
    public double? Minutes { get; set; }

    /// <summary>Only sent when true: the match is still being played in it.</summary>
    public bool? Ongoing { get; set; }

    /// <summary>The changes that opened it; not sent for the spell from the first look.</summary>
    public List<TacticalChangeResponse>? Changes { get; set; }

    /// <summary>Changes made too close to the end for a spell of their own; only sent when there are some.</summary>
    public List<TacticalChangeResponse>? LateChanges { get; set; }

    public string? Mentality { get; set; }
    public string? InPossessionFormation { get; set; }
    public string? OutOfPossessionFormation { get; set; }
    public int? GoalsFor { get; set; }
    public int? GoalsAgainst { get; set; }

    /// <summary>Counts, xG, and possession weighted by the minutes played; percentages and PPDA don't split by spell.</summary>
    public TeamMatchStatsResponse? For { get; set; }

    public TeamMatchStatsResponse? Against { get; set; }
}
