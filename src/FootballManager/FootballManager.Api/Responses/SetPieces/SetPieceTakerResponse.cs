namespace FootballManager.Api.Responses.SetPieces;

public class SetPieceTakerResponse
{
    /// <summary>His FM id. Null for a player outside the first-team squad.</summary>
    public int? Id { get; set; }

    public string? Name { get; set; }
}
