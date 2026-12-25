namespace FootballManager.Api.Responses.Matches;

/// <summary>A team's possession in its own thirds, each in percent of both teams' possession in the match.</summary>
public class PossessionZonesResponse
{
    public int? DefensiveThird { get; set; }
    public int? MiddleThird { get; set; }
    public int? FinalThird { get; set; }
}
