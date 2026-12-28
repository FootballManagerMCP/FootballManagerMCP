namespace FootballManager.Domain.SetPieces;

/// <summary>What a routine asks of some of its players, in the game's words.</summary>
public class SetPieceJob
{
    public required string Job { get; set; }

    public List<string> Players { get; set; } = [];
}
