namespace FootballManager.Domain.SetPieces;

public enum SetPieceType
{
    Corner,

    /// <summary>Within shooting distance.</summary>
    DirectFreeKick,

    WideFreeKick,

    /// <summary>Further from goal.</summary>
    DeepFreeKick,

    /// <summary>The team's own in the third it defends.</summary>
    DefensiveThirdThrowIn,

    MiddleThirdThrowIn,

    AttackingThirdThrowIn,

    /// <summary>The opposition's, which one routine defends wherever it's taken.</summary>
    ThrowIn
}
