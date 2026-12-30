namespace FootballManager.Api.Requests.SetPieces;

/// <summary>
/// Who or what comes first in each order, by id; the rest follow as they were. Left out, an order stays as it is. A squad
/// player who isn't among the takers yet is added.
/// </summary>
public class SetSetPieceOrdersRequest
{
    public List<int>? LeftFootedTakers { get; set; }
    public List<int>? RightFootedTakers { get; set; }
    public List<int>? RemovedLeftFootedTakers { get; set; }
    public List<int>? RemovedRightFootedTakers { get; set; }
    public List<int>? JobGroups { get; set; }

    /// <summary>The group of jobs whose players JobGroupPlayers puts first.</summary>
    public int? JobGroup { get; set; }

    public List<int>? JobGroupPlayers { get; set; }
    public List<int>? PenaltyTakers { get; set; }

    /// <summary>Jobs to give players in the set piece's first routine; not together with a change of order.</summary>
    public List<SetPieceJobChangeRequest>? Jobs { get; set; }
}
