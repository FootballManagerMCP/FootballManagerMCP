namespace FootballManager.Infrastructure.Dtos.Matches;

/// <summary>The players of each side the game has heat maps for, in the order their list indexes them.</summary>
internal sealed class BridgeHeatMapPlayersDto
{
    public List<BridgeChartPlayerDto>? HeatMapHomeTeamPlayerList { get; set; }
    public List<BridgeChartPlayerDto>? HeatMapAwayTeamPlayerList { get; set; }
}
