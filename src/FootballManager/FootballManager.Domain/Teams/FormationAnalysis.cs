namespace FootballManager.Domain.Teams;

/// <summary>
/// A team's formation analysis, as the game's Data Hub shows it: the shapes it used, and the shapes its opponents
/// used against it, each split into in and out of possession, for the current season.
/// </summary>
public class FormationAnalysis
{
    public int TeamId { get; set; }
    public string TeamName { get; set; } = string.Empty;

    /// <summary>The team's own shapes.</summary>
    public FormationPhases Used { get; set; } = new();

    /// <summary>Its opponents' shapes.</summary>
    public FormationPhases Faced { get; set; } = new();
}

/// <summary>
/// Shapes in possession, where chances are the team's chances for, and out of possession, where chances are its
/// chances against.
/// </summary>
public class FormationPhases
{
    public List<FormationUsage> InPossession { get; set; } = [];
    public List<FormationUsage> OutOfPossession { get; set; } = [];
}

/// <summary>One shape in one phase, most used first.</summary>
public class FormationUsage
{
    /// <summary>The game's shape name, e.g. "4-2-3-1 DM AM Wide".</summary>
    public string Formation { get; set; } = string.Empty;

    public int Minutes { get; set; }

    /// <summary>Share of the team's minutes in this phase, in percent.</summary>
    public double MinutesPercentage { get; set; }

    /// <summary>Matches started in this shape.</summary>
    public int Starts { get; set; }

    /// <summary>Chances for in possession, chances against out of possession.</summary>
    public int Chances { get; set; }

    /// <summary>Minutes per chance; null when there was no chance.</summary>
    public int? MinutesPerChance { get; set; }
}
