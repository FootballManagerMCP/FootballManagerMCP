namespace FootballManager.Api.Requests.SetPieces;

/// <summary>What to answer the game's set piece wizard, by key. A question left out gets the staff's recommendation.</summary>
public class SetSetPiecesRequest
{
    /// <summary>NearPost, Central or FarPost.</summary>
    public string? Delivery { get; set; }

    /// <summary>Inswinger or Outswinger.</summary>
    public string? Cross { get; set; }

    /// <summary>GuardCounter, Balanced or StayHigh.</summary>
    public string? AttackingBalance { get; set; }

    /// <summary>Zonal, Hybrid or Player.</summary>
    public string? Marking { get; set; }

    /// <summary>None, NearPost or BothPosts.</summary>
    public string? Posts { get; set; }

    /// <summary>DefendBox, CounterAttack or Balanced.</summary>
    public string? DefensiveBalance { get; set; }
}
