namespace FootballManager.Domain.SetPieces;

/// <summary>What the game's set piece wizard asks before it draws up every routine.</summary>
public enum SetPieceQuestion
{
    /// <summary>Where corners and crossed free kicks go.</summary>
    Delivery,

    /// <summary>Which way they bend.</summary>
    Cross,

    /// <summary>How many players go forward, and how many stay back against a counter-attack.</summary>
    AttackingBalance,

    /// <summary>How the opposition's players are marked.</summary>
    Marking,

    /// <summary>Which posts are guarded.</summary>
    Posts,

    /// <summary>How many players come back to defend, and how many stay up for a counter-attack.</summary>
    DefensiveBalance
}
