namespace FootballManager.Domain.Matches.Playing;

/// <summary>The user's match at one look, from the user's side: enough to know whether to stop it.</summary>
public sealed record MatchStanding
{
    public MatchStage Stage { get; init; }

    /// <summary>The game's own key for what its Continue button stands at, e.g. "SubmitTeam".</summary>
    public string? Key { get; init; }

    /// <summary>The match screen is up.</summary>
    public bool IsOnScreen { get; init; }

    public string? Opponent { get; init; }

    /// <summary>"49:25".</summary>
    public string? Clock { get; init; }

    /// <summary>The game's key for the part of the match, e.g. "SecondHalf".</summary>
    public string? Period { get; init; }

    public int? GoalsFor { get; init; }
    public int? GoalsAgainst { get; init; }

    /// <summary>The players sent off, of both sides.</summary>
    public int? RedCards { get; init; }

    /// <summary>The user's players hurt so far, on the pitch or taken off since.</summary>
    public int? InjuredPlayers { get; init; }

    /// <summary>
    /// The game has opened its tactics screen by itself, for a hurt player who can't go on, and holds the match until
    /// it's closed.
    /// </summary>
    public bool IsHeldForInjury { get; init; }
}
