using FootballManager.Domain.Tactics;

namespace FootballManager.Domain.Players;

/// <summary>
/// How effective the game rates a player in one place of one of the user's tactics, as his scout report lists his best
/// places.
/// </summary>
public class PlayerTacticalFit
{
    /// <summary>The user's tactic slot, 1 to 3.</summary>
    public int Slot { get; set; }

    public string? Tactic { get; set; }

    /// <summary>The game's label with the ball: position and role abbreviations in its display language.</summary>
    public string? InPossession { get; set; }

    /// <summary>The game's label without the ball.</summary>
    public string? OutOfPossession { get; set; }

    /// <summary>0-100; a range while his scouting is incomplete.</summary>
    public Rating? Effectiveness { get; set; }
}
