namespace FootballManager.Domain.Matches.Editing;

/// <summary>A player to take off and the substitute to bring on in his place, by FM id.</summary>
public class SubstitutionChange
{
    public int PlayerOff { get; set; }
    public int PlayerOn { get; set; }
}
