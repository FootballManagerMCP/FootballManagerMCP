namespace FootballManager.Api.Responses.SetPieces;

public class SetPieceJobResponse
{
    /// <summary>In the game's words.</summary>
    public string Job { get; set; } = string.Empty;

    public List<string> Players { get; set; } = [];
}
