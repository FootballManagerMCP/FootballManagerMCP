namespace FootballManager.Application.Services;

/// <summary>How often to look at the game after pressing Continue, and how long to wait for it.</summary>
public sealed record ContinuePacing
{
    public TimeSpan Poll { get; init; } = TimeSpan.FromMilliseconds(250);

    /// <summary>A press shows within half a second or so.</summary>
    public TimeSpan Reaction { get; init; } = TimeSpan.FromSeconds(4);

    /// <summary>A day takes seconds, a busy one longer. Stays under the three minutes the MCP server gives a call.</summary>
    public TimeSpan Processing { get; init; } = TimeSpan.FromMinutes(2);
}
