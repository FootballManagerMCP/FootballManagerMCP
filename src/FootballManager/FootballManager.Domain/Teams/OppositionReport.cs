namespace FootballManager.Domain.Teams;

/// <summary>
/// A team's opposition report overview and team news. Strengths and weaknesses come from the user's scouting: they
/// are empty for a team the user's scouts haven't reported on.
/// </summary>
public class OppositionReport
{
    public int TeamId { get; set; }
    public string TeamName { get; set; } = string.Empty;

    /// <summary>The staff member who wrote the report.</summary>
    public string? Scout { get; set; }

    /// <summary>The game's view of the next meeting with the user's team, e.g. a close contest.</summary>
    public string? Assessment { get; set; }

    public ReportPlayer? KeyPlayer { get; set; }
    public List<ReportNote> Strengths { get; set; } = [];
    public List<ReportNote> Weaknesses { get; set; } = [];
    public List<InjuredPlayer> Injuries { get; set; } = [];

    /// <summary>The game's line on who is due back, e.g. "1 player expected to return vs Chelsea".</summary>
    public string? ReturnsNote { get; set; }

    public List<BannedPlayer> Suspensions { get; set; } = [];
}

public class ReportPlayer
{
    public int? PlayerId { get; set; }
    public string? Name { get; set; }
}

/// <summary>One point of the report: its topic (e.g. "Corners") and the scout's sentence.</summary>
public class ReportNote
{
    public string Topic { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
}

public class InjuredPlayer
{
    public int? PlayerId { get; set; }
    public string? Name { get; set; }
    public string? Positions { get; set; }
    public string? Injury { get; set; }

    /// <summary>The game's text, e.g. "Expected to return in 2 - 3 weeks", and the days it counts.</summary>
    public string? Return { get; set; }

    public int? ReturnDays { get; set; }
}

public class BannedPlayer
{
    public int? PlayerId { get; set; }
    public string? Name { get; set; }

    /// <summary>E.g. "Sending off", "5 yellow cards".</summary>
    public string? Reason { get; set; }

    public int? MatchesRemaining { get; set; }

    /// <summary>Which matches the ban covers, e.g. "English" (all English competitions).</summary>
    public string? Scope { get; set; }
}
