namespace FootballManager.Domain.SetPieces;

/// <summary>A player or a group of jobs, in its place in an order.</summary>
public class SetPieceOrderEntry
{
    /// <summary>What tells it from the others in the order: the player's place in the game's database, or the group's id.</summary>
    public int Key { get; set; }

    /// <summary>The player's FM id or the group's id. Null for a player outside the first-team squad.</summary>
    public int? Id { get; set; }

    /// <summary>A group's is the game's text, in its display language.</summary>
    public string? Name { get; set; }

    /// <summary>For a group of jobs, who gets them, best suited first.</summary>
    public List<SetPieceOrderEntry> Players { get; set; } = [];
}
