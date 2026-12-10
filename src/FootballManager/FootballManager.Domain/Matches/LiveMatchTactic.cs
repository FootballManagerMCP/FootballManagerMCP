namespace FootballManager.Domain.Matches;

/// <summary>One look at the tactic of the user's match while it's being played.</summary>
public class LiveMatchTactic
{
    /// <summary>"2030-10-25".</summary>
    public string? Date { get; set; }

    /// <summary>The user's team.</summary>
    public int TeamId { get; set; }

    public string? Opponent { get; set; }

    /// <summary>The match clock as the match screen shows it, e.g. "49:25".</summary>
    public string? Clock { get; set; }

    /// <summary>The game's key for the part of the match, e.g. "FirstHalf", "HalfTime".</summary>
    public string? Period { get; set; }

    public required MatchTactic Tactic { get; set; }
}
