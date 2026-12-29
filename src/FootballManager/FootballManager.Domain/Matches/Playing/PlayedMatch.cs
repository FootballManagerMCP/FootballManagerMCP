namespace FootballManager.Domain.Matches.Playing;

/// <summary>The user's match played up to its next check: where it stands, why it was stopped, and the match in full.</summary>
public class PlayedMatch
{
    /// <summary>The match was taken further. False for a dry run.</summary>
    public bool Applied { get; set; }

    /// <summary>The save open in the game.</summary>
    public string? Save { get; set; }

    public MatchStanding Standing { get; set; } = new();

    /// <summary>Null for a dry run.</summary>
    public MatchStop? StoppedBy { get; set; }

    /// <summary>The match as it stands, as get_live_match reads it; null when none is on, or it couldn't be read.</summary>
    public LiveMatch? Match { get; set; }
}
