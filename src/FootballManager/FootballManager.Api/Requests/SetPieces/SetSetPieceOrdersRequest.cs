namespace FootballManager.Api.Requests.SetPieces;

/// <summary>Who or what comes first in each order, by id; the rest follow as they were. Left out, an order stays as it is.</summary>
public class SetSetPieceOrdersRequest
{
    public List<int>? LeftFootedTakers { get; set; }
    public List<int>? RightFootedTakers { get; set; }
    public List<int>? JobGroups { get; set; }
    public List<int>? PenaltyTakers { get; set; }
}
