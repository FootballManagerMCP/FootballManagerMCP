namespace FootballManager.Api.Responses.SetPieces;

/// <summary>The orders for an attacking set piece, first choice first.</summary>
public class SetPieceOrdersResponse
{
    /// <summary>Who picks the takers: the user or a member of staff.</summary>
    public string? TakersBy { get; set; }

    /// <summary>Who picks the player for each job.</summary>
    public string? PlayersBy { get; set; }

    public List<SetPieceTakerResponse> LeftFootedTakers { get; set; } = [];
    public List<SetPieceTakerResponse> RightFootedTakers { get; set; } = [];
    public List<SetPieceJobGroupResponse> JobGroups { get; set; } = [];

    /// <summary>The same for every set piece.</summary>
    public List<SetPieceTakerResponse> PenaltyTakers { get; set; } = [];
}
