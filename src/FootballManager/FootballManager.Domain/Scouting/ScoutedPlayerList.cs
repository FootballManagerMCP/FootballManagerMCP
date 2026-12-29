namespace FootballManager.Domain.Scouting;

/// <summary>Players from one of the user's scouting lists, best graded first.</summary>
public class ScoutedPlayerList
{
    public ScoutingSource Source { get; set; }

    /// <summary>The game's display name for the shortlist that was read.</summary>
    public string? Shortlist { get; set; }

    /// <summary>The count from the shortlist dropdown, which can exceed the size of the game's player table.</summary>
    public int? ShortlistSize { get; set; }

    /// <summary>The focus the players come from, when <see cref="Source"/> is a focus.</summary>
    public RecruitmentFocus? Focus { get; set; }

    /// <summary>Which of the focus's players, when <see cref="Source"/> is a focus.</summary>
    public FocusPool? Pool { get; set; }

    /// <summary>The game's player search as its screen holds it, when <see cref="Source"/> is the search.</summary>
    public PlayerSearchStatus? Search { get; set; }

    /// <summary>The size of the game's player table before any limit.</summary>
    public int Total { get; set; }

    public List<ScoutedPlayer> Players { get; set; } = [];

    /// <summary>True when hidden data was asked for but the game masked all of it (no In-Game Editor).</summary>
    public bool HiddenDataMasked { get; set; }
}
