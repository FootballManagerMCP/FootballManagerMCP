namespace FootballManager.Domain.Matches;

/// <summary>One team's charts, each team attacking towards y 100.</summary>
public class TeamCharts
{
    /// <summary>Where the team had the ball; null when the game has none for the match.</summary>
    public PossessionZones? ActionZones { get; set; }

    /// <summary>The eleven who played the most minutes together; null when the game no longer keeps them.</summary>
    public List<ChartPlayer>? Players { get; set; }

    /// <summary>The passing links between those eleven, strongest first; null as for the players.</summary>
    public List<PassLink>? PassLinks { get; set; }
}
