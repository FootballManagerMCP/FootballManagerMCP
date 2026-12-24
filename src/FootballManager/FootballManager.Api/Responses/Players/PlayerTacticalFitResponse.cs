namespace FootballManager.Api.Responses.Players;

/// <summary>How effective the game rates a player in one place of one of the user's tactics.</summary>
public class PlayerTacticalFitResponse
{
    /// <summary>The user's tactic slot: 1, 2 or 3.</summary>
    public int Slot { get; set; }

    public string? Tactic { get; set; }

    /// <summary>The game's label: position and role abbreviations in its display language, e.g. "DCL (BCB)".</summary>
    public string? InPossession { get; set; }

    public string? OutOfPossession { get; set; }

    /// <summary>0-100: "71", or "62-75" while his scouting is incomplete.</summary>
    public string? Effectiveness { get; set; }
}
