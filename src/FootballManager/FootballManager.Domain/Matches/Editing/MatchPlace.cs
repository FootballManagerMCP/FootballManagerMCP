namespace FootballManager.Domain.Matches.Editing;

/// <summary>A place of the user's matchday squad in the match being played, and where its player stands.</summary>
public class MatchPlace
{
    /// <summary>The game's team selection index: 0 to 10 for the starters, from 11 for the substitutes.</summary>
    public int Index { get; set; }

    public int PlayerId { get; set; }
    public string? Name { get; set; }
    public bool IsOnPitch { get; set; }

    /// <summary>FM's code, e.g. "DCL"; null for a player who isn't on the pitch.</summary>
    public string? Position { get; set; }

    /// <summary>He's on the pitch or has been: a substitute who hasn't can still come on.</summary>
    public bool HasPlayed { get; set; }
}
