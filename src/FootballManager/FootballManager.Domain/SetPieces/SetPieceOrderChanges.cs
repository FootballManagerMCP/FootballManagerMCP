namespace FootballManager.Domain.SetPieces;

/// <summary>Who or what comes first in each order, by id; the rest follow as they were. Null leaves an order alone.</summary>
public class SetPieceOrderChanges
{
    public List<int>? LeftFootedTakers { get; set; }

    public List<int>? RightFootedTakers { get; set; }

    public List<int>? JobGroups { get; set; }

    public List<int>? PenaltyTakers { get; set; }

    public List<int>? For(SetPieceOrder order)
    {
        return order switch
        {
            SetPieceOrder.LeftFootedTakers => LeftFootedTakers,
            SetPieceOrder.RightFootedTakers => RightFootedTakers,
            SetPieceOrder.JobGroups => JobGroups,
            _ => PenaltyTakers
        };
    }
}
