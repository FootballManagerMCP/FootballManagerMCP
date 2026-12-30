namespace FootballManager.Api.Responses.SetPieces;

public class SetPieceJobGroupResponse
{
    public int Id { get; set; }

    /// <summary>The game's text, in its display language.</summary>
    public string? Name { get; set; }

    /// <summary>Who gets the group's jobs, first choice first.</summary>
    public List<SetPieceTakerResponse> Players { get; set; } = [];
}
