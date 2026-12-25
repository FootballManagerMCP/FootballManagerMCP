namespace FootballManager.Infrastructure.Dtos.Matches;

/// <summary>A fixture's Data Hub charts. The pass maps and positions are null once the game has dropped them.</summary>
internal sealed class BridgeMatchChartsDto
{
    public BridgeActionZonesDto? ActionZonesVisualisation { get; set; }
    public BridgePassMapDto? HomePassMap { get; set; }
    public BridgePassMapDto? AwayPassMap { get; set; }
    public BridgeAveragePositionMapDto? HomeAveragePositionMap { get; set; }
    public BridgeAveragePositionMapDto? AwayAveragePositionMap { get; set; }
}
