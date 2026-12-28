namespace FootballManager.Domain.Continuing;

/// <summary>What the game's Continue button stands at.</summary>
public enum ContinueStep
{
    /// <summary>Nothing holds the game: it moves on in time.</summary>
    Advance,

    /// <summary>Unread messages come first: it opens the next one.</summary>
    OpenMessages,

    /// <summary>A message waits for an answer, and the game doesn't move on before it.</summary>
    AnswerMessage,

    /// <summary>The game is busy: processing, or saving.</summary>
    Wait,

    /// <summary>It leads to one of the game's own screens or flows, e.g. a match.</summary>
    GameScreen
}
