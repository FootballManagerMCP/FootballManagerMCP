namespace FootballManager.Domain.SetPieces;

/// <summary>The orders for one of the team's attacking set pieces, and that of its penalty takers. First choice first.</summary>
public class SetPieceOrders
{
    /// <summary>Who picks the takers: the user, or the member of staff they left it to.</summary>
    public string? TakersBy { get; set; }

    /// <summary>Who picks the player for each job.</summary>
    public string? PlayersBy { get; set; }

    public List<SetPieceOrderEntry> LeftFootedTakers { get; set; } = [];

    public List<SetPieceOrderEntry> RightFootedTakers { get; set; } = [];

    public List<SetPieceOrderEntry> JobGroups { get; set; } = [];

    public List<SetPieceOrderEntry> PenaltyTakers { get; set; } = [];

    public List<SetPieceOrderEntry> For(SetPieceOrder order)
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
