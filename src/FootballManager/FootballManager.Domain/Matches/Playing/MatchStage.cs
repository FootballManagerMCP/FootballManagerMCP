namespace FootballManager.Domain.Matches.Playing;

/// <summary>Where the user's match stands.</summary>
public enum MatchStage
{
    /// <summary>There's no match to play now.</summary>
    None,

    /// <summary>Match day: the game waits for the team to be confirmed.</summary>
    TeamSelection,

    /// <summary>The match is being got ready: loading, or walking out.</summary>
    Loading,

    /// <summary>Before kick-off or between two periods: the game waits for the user to go on.</summary>
    Break,

    /// <summary>The clock is running.</summary>
    Playing,

    /// <summary>Stopped during play, by the user or by the game.</summary>
    Paused,

    /// <summary>Over, with the match screen still up.</summary>
    FullTime,

    /// <summary>The match screen shows something only the user can answer.</summary>
    GameScreen
}
