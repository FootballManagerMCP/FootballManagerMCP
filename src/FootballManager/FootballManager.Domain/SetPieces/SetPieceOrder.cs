namespace FootballManager.Domain.SetPieces;

/// <summary>An order the user can change on the set piece screen.</summary>
public enum SetPieceOrder
{
    LeftFootedTakers,
    RightFootedTakers,

    /// <summary>The groups of jobs, the first being given its players first.</summary>
    JobGroups,

    /// <summary>The same for every set piece.</summary>
    PenaltyTakers
}
