namespace FootballManager.Domain.Matches.Playing;

/// <summary>Why the match was stopped at.</summary>
public enum MatchStop
{
    /// <summary>The minute asked for, or the next regular check.</summary>
    Minute,

    /// <summary>A goal, for either side, or one ruled out.</summary>
    ScoreChanged,

    /// <summary>A player sent off, of either side.</summary>
    RedCard,

    /// <summary>
    /// One of the user's players hurt. The game plays on with them on the pitch, or holds the match for a replacement when
    /// they can't.
    /// </summary>
    PlayerInjured,

    /// <summary>The game stopped the match by itself, or the user did.</summary>
    Interrupted,

    /// <summary>The end of a period, with another to come.</summary>
    Break,

    /// <summary>The final whistle.</summary>
    FullTime,

    /// <summary>The match was left after its end.</summary>
    LeftMatch,

    /// <summary>The time for one call was up first.</summary>
    TimeLimit,

    /// <summary>The game shows something only the user can answer.</summary>
    GameScreen
}
