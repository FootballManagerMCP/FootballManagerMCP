namespace FootballManager.Domain.Teams;

/// <summary>A player close to a ban for yellow cards, as the game's list of potential bans has him.</summary>
public class BookingRisk
{
    public int? PlayerId { get; set; }
    public string? Name { get; set; }

    /// <summary>Which matches the cards count in, e.g. "English" or one cup's name.</summary>
    public string? Scope { get; set; }

    public int? YellowCards { get; set; }
    public int? BanThreshold { get; set; }

    /// <summary>The game's line, e.g. "1 booking from ban (1 match)".</summary>
    public string? Description { get; set; }

    /// <summary>The next match where a booking counts towards this ban.</summary>
    public BanMatch? NextMatchAtRisk { get; set; }
}
