namespace FootballManager.Domain.Teams;

/// <summary>
/// A team's goal analysis for the season, as its team report shows it: how its goals come and how it concedes, and the
/// game's notes on its set pieces.
/// </summary>
public class GoalAnalysis
{
    public int TeamId { get; set; }
    public string TeamName { get; set; } = string.Empty;
    public GoalPattern Scoring { get; set; } = new();
    public GoalPattern Conceding { get; set; } = new();

    /// <summary>The game's set-piece notes, one per topic (e.g. "Goals from set pieces").</summary>
    public List<SetPieceNote> SetPieces { get; set; } = [];
}

/// <summary>Goals and the assists for them, counted different ways. Keys are the game's own labels.</summary>
public class GoalPattern
{
    /// <summary>Goals per period of the match: "1-15", "16-30", "31-45", "46-60", "61-75", "76-90", "90+".</summary>
    public Dictionary<string, int> ByMinute { get; set; } = [];

    /// <summary>Goals per shot location, e.g. "SixYardBox", "PenaltyBoxNearSpot", "OutsideBoxLeftCentral".</summary>
    public Dictionary<string, int> ByShotLocation { get; set; } = [];

    /// <summary>Goals per shot type, e.g. "Placed shot", "Header", "Penalty".</summary>
    public Dictionary<string, int> ByShotType { get; set; } = [];

    /// <summary>Goals per position of the scorer, e.g. "Striker", "AttackingMidfieldRight".</summary>
    public Dictionary<string, int> ByScorerPosition { get; set; } = [];

    /// <summary>Assists per location, e.g. "InsideBox", "OutsideBoxLeft", "OwnHalf".</summary>
    public Dictionary<string, int> AssistsByLocation { get; set; } = [];

    /// <summary>Assists per type, e.g. "Cross", "Through Ball", "Corner".</summary>
    public Dictionary<string, int> AssistsByType { get; set; } = [];

    /// <summary>The game's own one-line findings, e.g. how many assists came from crosses.</summary>
    public List<string> Notes { get; set; } = [];
}

public class SetPieceNote
{
    public string Topic { get; set; } = string.Empty;
    public string Note { get; set; } = string.Empty;
}
