namespace FootballManager.Domain.Matches;

/// <summary>The score and both teams' numbers so far, from the user's side, at one moment of a match.</summary>
public class MatchNumbers
{
    public int? GoalsFor { get; set; }
    public int? GoalsAgainst { get; set; }
    public TeamMatchStats? For { get; set; }
    public TeamMatchStats? Against { get; set; }
}
