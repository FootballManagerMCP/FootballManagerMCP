namespace FootballManager.Domain.Matches;

/// <summary>A player on the pitch in the tactic a match is being played with.</summary>
public class MatchTacticPlayer
{
    public int PlayerId { get; set; }
    public string? Name { get; set; }

    /// <summary>FM's code, with the side of a central line, e.g. "DCL".</summary>
    public string? Position { get; set; }

    /// <summary>The role's key, the game's English identifier as set_tactic takes it.</summary>
    public string? Role { get; set; }

    public string? OutOfPossessionPosition { get; set; }
    public string? OutOfPossessionRole { get; set; }
}
