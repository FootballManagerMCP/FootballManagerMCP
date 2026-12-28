namespace FootballManager.Infrastructure.Dtos.Matches;

internal sealed class BridgeChartPlayerDto
{
    public BridgeReferenceDto? Player { get; set; }
    public int? SquadNumber { get; set; }
    public BridgeChartPointDto? AveragePosition { get; set; }
}
