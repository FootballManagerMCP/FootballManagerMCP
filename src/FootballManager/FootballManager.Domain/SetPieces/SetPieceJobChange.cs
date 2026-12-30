namespace FootballManager.Domain.SetPieces;

/// <summary>The job to give a player, in the game's words.</summary>
public class SetPieceJobChange
{
    public int PlayerId { get; set; }

    public string Job { get; set; } = "";
}
