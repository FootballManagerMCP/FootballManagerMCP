namespace FootballManager.Domain.Teams;

/// <summary>
/// The Data Hub's analysis of a team this season: the analyst's overall view, the general, attacking and defending
/// performance against the league, and the analyst's key findings on its players.
/// </summary>
public class DataHubReport
{
    public int TeamId { get; set; }
    public string TeamName { get; set; } = string.Empty;

    /// <summary>The analyst's overall view, e.g. "...good in both defence and attack...".</summary>
    public string? Summary { get; set; }

    /// <summary>General Performance, Team Attacking and Team Defending, when the game has them.</summary>
    public List<PerformanceArea> Areas { get; set; } = [];

    public List<KeyFinding> KeyFindings { get; set; } = [];
}

public class PerformanceArea
{
    /// <summary>The game's graph name, e.g. "General Performance".</summary>
    public string Area { get; set; } = string.Empty;

    /// <summary>The game's text, e.g. "...above average statistically. Concedes far fewer goals...".</summary>
    public string? Summary { get; set; }

    public string? TimeFrame { get; set; }
    public List<DataHubStat> Stats { get; set; } = [];
}

public class KeyFinding
{
    /// <summary>The game's graph name, e.g. "Defending - Defenders".</summary>
    public string Topic { get; set; } = string.Empty;

    /// <summary>Names the player or group, e.g. "Nikola Milenković is performing well above average...".</summary>
    public string? Summary { get; set; }

    public List<DataHubStat> Stats { get; set; } = [];
}

public class DataHubStat
{
    public string Name { get; set; } = string.Empty;
    public string? ShortName { get; set; }
    public double? Value { get; set; }

    /// <summary>The value the game compares against: the league average.</summary>
    public double? Average { get; set; }

    /// <summary>The lowest and highest values in the comparison.</summary>
    public double? Min { get; set; }

    public double? Max { get; set; }

    /// <summary>True when a lower value is better, e.g. goals conceded.</summary>
    public bool LowerIsBetter { get; set; }
}
