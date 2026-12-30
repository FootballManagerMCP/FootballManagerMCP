namespace FootballManager.Domain.SetPieces;

/// <summary>The job one player has in a routine, and those he can be given.</summary>
public class SetPiecePlayerJob
{
    /// <summary>The player's place in the game's database.</summary>
    public int Key { get; set; }

    /// <summary>His FM id. Null for a player outside the first-team squad.</summary>
    public int? PlayerId { get; set; }

    public string? PlayerName { get; set; }

    /// <summary>The game's text, in its display language.</summary>
    public string? Job { get; set; }

    public List<SetPieceJobOption> Options { get; set; } = [];
}
