namespace FootballManager.Api.Responses.SetPieces;

public class SetPieceJobOptionResponse
{
    public string? Job { get; set; }

    /// <summary>As many players as the game allows hold it: one of them needs another job first.</summary>
    public bool IsTaken { get; set; }
}
