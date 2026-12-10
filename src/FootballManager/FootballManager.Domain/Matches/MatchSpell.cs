namespace FootballManager.Domain.Matches;

/// <summary>A stretch of a watched match between the user's changes, with the score and both teams' numbers in it.</summary>
public class MatchSpell
{
    /// <summary>The match clock it starts at: the first look, or the first of the changes that opened it.</summary>
    public string? From { get; set; }

    public string? To { get; set; }

    /// <summary>Match minutes played in it; null when the clock doesn't tell.</summary>
    public double? Minutes { get; set; }

    /// <summary>The match is still being played in it.</summary>
    public bool Ongoing { get; set; }

    /// <summary>The changes that opened it, in order; none for the spell from the first look.</summary>
    public List<TacticalChange> Changes { get; set; } = [];

    /// <summary>Changes made too close to the end to make a spell of their own: its numbers include their minutes.</summary>
    public List<TacticalChange> LateChanges { get; set; } = [];

    /// <summary>The mentality and formations in force once the changes that opened it were made.</summary>
    public string? Mentality { get; set; }

    public string? InPossessionFormation { get; set; }
    public string? OutOfPossessionFormation { get; set; }

    public int? GoalsFor { get; set; }
    public int? GoalsAgainst { get; set; }

    /// <summary>
    /// The user's numbers in the spell: counts, xG, and possession weighted by the minutes played. Percentages and PPDA
    /// don't split by spell and are left out. Null when the game didn't give the numbers at one of its ends.
    /// </summary>
    public TeamMatchStats? For { get; set; }

    public TeamMatchStats? Against { get; set; }
}
