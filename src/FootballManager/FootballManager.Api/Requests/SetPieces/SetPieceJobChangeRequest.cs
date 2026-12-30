namespace FootballManager.Api.Requests.SetPieces;

public class SetPieceJobChangeRequest
{
    public int PlayerId { get; set; }

    /// <summary>The job in the game's words, one of the player's options.</summary>
    public string? Job { get; set; }
}
