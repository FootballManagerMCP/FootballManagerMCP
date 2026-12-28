namespace FootballManager.Api.Responses.Matches;

/// <summary>The Data Hub charts of a match: where both teams played, and how their players linked up.</summary>
public class MatchChartsResponse
{
    public required MatchSummaryResponse Summary { get; set; }
    public TeamChartsResponse? Team { get; set; }
    public TeamChartsResponse? Opponent { get; set; }

    /// <summary>One player's heat map, when asked for (the teams' charts are left out then).</summary>
    public PlayerHeatMapResponse? HeatMap { get; set; }
}
