namespace FootballManager.Application.Services;

/// <summary>How often to look at a match being played, and how long to wait for it.</summary>
public sealed record MatchPacing
{
    /// <summary>Between highlights a second takes most of a match minute, so looks are close together.</summary>
    public TimeSpan Poll { get; init; } = TimeSpan.FromMilliseconds(200);

    /// <summary>How long a press is given to show.</summary>
    public TimeSpan Reaction { get; init; } = TimeSpan.FromSeconds(8);

    /// <summary>How long the match is given to load.</summary>
    public TimeSpan Loading { get; init; } = TimeSpan.FromSeconds(90);

    /// <summary>One call in all. Stays under the three minutes the MCP server gives it, with time to read the match.</summary>
    public TimeSpan Call { get; init; } = TimeSpan.FromSeconds(140);
}
