namespace FootballManager.Domain.Teams;

/// <summary>
/// The line-up the game expects a team to play next, as its opposition report predicts it: the shape, each player's
/// position, and their role and duty in and out of possession.
/// </summary>
public class ExpectedLineup
{
    public int TeamId { get; set; }
    public string TeamName { get; set; } = string.Empty;

    /// <summary>The game's shape name, e.g. "4-2-3-1 DM AM Wide".</summary>
    public string? Formation { get; set; }

    /// <summary>The game's one-line note on how the team sets up, e.g. a more cautious mentality away.</summary>
    public string? Summary { get; set; }

    public List<ExpectedPlayer> Players { get; set; } = [];
}

/// <summary>A player of the expected line-up. Roles and duties are the game's keys (e.g. "InsideForward", "Attack").</summary>
public class ExpectedPlayer
{
    public int? PlayerId { get; set; }
    public string? Name { get; set; }

    /// <summary>Position code, e.g. "AMR".</summary>
    public string? Position { get; set; }

    public string? Role { get; set; }
    public string? Duty { get; set; }
    public string? OutOfPossessionRole { get; set; }
    public string? OutOfPossessionDuty { get; set; }
}
