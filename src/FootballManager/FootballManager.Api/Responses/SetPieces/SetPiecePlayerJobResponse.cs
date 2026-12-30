namespace FootballManager.Api.Responses.SetPieces;

public class SetPiecePlayerJobResponse
{
    public int? PlayerId { get; set; }
    public string? PlayerName { get; set; }

    /// <summary>The game's text, in its display language.</summary>
    public string? Job { get; set; }

    /// <summary>The jobs he can be given.</summary>
    public List<SetPieceJobOptionResponse> Options { get; set; } = [];
}
