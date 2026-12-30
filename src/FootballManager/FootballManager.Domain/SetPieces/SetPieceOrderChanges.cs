namespace FootballManager.Domain.SetPieces;

/// <summary>Who or what comes first in each order, by id; the rest follow as they were. Null leaves an order alone.</summary>
public class SetPieceOrderChanges
{
    public List<int>? LeftFootedTakers { get; set; }

    public List<int>? RightFootedTakers { get; set; }

    /// <summary>Players taken out of the left-footed takers.</summary>
    public List<int>? RemovedLeftFootedTakers { get; set; }

    public List<int>? RemovedRightFootedTakers { get; set; }

    public List<int>? JobGroups { get; set; }

    /// <summary>The group of jobs that <see cref="JobGroupPlayers"/> is for.</summary>
    public int? JobGroup { get; set; }

    /// <summary>Who comes first within one group of jobs; the rest follow as they were.</summary>
    public List<int>? JobGroupPlayers { get; set; }

    public List<int>? PenaltyTakers { get; set; }

    /// <summary>Jobs to give players in the first routine. An order decides who gets which job, so not with a change of one.</summary>
    public List<SetPieceJobChange>? Jobs { get; set; }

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

    public List<int> RemovedFrom(SetPieceOrder order)
    {
        return order switch
        {
            SetPieceOrder.LeftFootedTakers => RemovedLeftFootedTakers,
            SetPieceOrder.RightFootedTakers => RemovedRightFootedTakers,
            _ => null
        } ?? [];
    }
}
