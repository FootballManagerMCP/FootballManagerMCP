namespace FootballManager.Infrastructure.Dtos.Matches;

internal sealed class BridgeAveragePositionMapDto
{
    public List<BridgeChartPlayerDto>? CombinedPlayerData { get; set; }
    public List<BridgeChartPlayerDto>? InPossessionPlayerData { get; set; }
    public List<BridgeChartPlayerDto>? OutOfPossessionPlayerData { get; set; }
    public BridgePitchDto? TeamMatchVisualisationData { get; set; }
}
