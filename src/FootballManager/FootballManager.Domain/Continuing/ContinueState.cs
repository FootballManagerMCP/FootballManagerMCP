namespace FootballManager.Domain.Continuing;

/// <summary>Where the game stands: its Continue button, the date, and the messages waiting.</summary>
public sealed record ContinueState
{
    public ContinueStep Step { get; init; }

    /// <summary>The game's own key for the button's state, e.g. "NeedAction".</summary>
    public string? Key { get; init; }

    /// <summary>The in-game date, "2026-07-14".</summary>
    public string? Date { get; init; }

    public int? Unread { get; init; }
}
