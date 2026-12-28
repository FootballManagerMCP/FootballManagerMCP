namespace FootballManager.Domain.Teams;

public class BannedPlayer
{
    public int? PlayerId { get; set; }
    public string? Name { get; set; }

    /// <summary>E.g. "Sending off", "5 yellow cards".</summary>
    public string? Reason { get; set; }

    public int? MatchesRemaining { get; set; }

    /// <summary>
    /// Which matches the ban covers, e.g. "English". A cup can count its own cards, so NextAvailable decides, not the name.
    /// </summary>
    public string? Scope { get; set; }

    /// <summary>The first match after the ban, as the game has it; null when it gives none.</summary>
    public BanMatch? NextAvailable { get; set; }
}
