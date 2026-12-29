namespace FootballManager.Domain.Scouting;

/// <summary>The players read from a scouting list, and how many it holds in all.</summary>
public class ScoutedPlayerPage
{
    public List<ScoutedPlayer> Players { get; set; } = [];

    /// <summary>The game's display name for the shortlist that was read.</summary>
    public string? Shortlist { get; set; }

    /// <summary>The count from the shortlist dropdown, which can exceed the size of the game's player table.</summary>
    public int? ShortlistSize { get; set; }

    /// <summary>The size of the game's player table before any limit.</summary>
    public int Total { get; set; }

    /// <summary>The search screen's state, for the player search.</summary>
    public PlayerSearchStatus? Search { get; set; }
}
