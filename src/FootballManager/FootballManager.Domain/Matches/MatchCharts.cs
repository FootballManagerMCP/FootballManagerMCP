namespace FootballManager.Domain.Matches;

/// <summary>The Data Hub charts of a match: where both teams played, and how their players linked up.</summary>
public class MatchCharts
{
    public required MatchSummary Summary { get; set; }
    public TeamCharts? Team { get; set; }
    public TeamCharts? Opponent { get; set; }

    /// <summary>One player's heat map, when asked for (the teams' charts are left out then).</summary>
    public PlayerHeatMap? HeatMap { get; set; }
}
