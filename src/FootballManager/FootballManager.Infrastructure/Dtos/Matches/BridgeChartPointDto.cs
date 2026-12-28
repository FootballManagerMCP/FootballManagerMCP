namespace FootballManager.Infrastructure.Dtos.Matches;

/// <summary>A place on the pitch in its own units, from the centre spot: X to the team's right, Y towards the opponent's goal.</summary>
internal sealed class BridgeChartPointDto
{
    public double? XaxisData { get; set; }
    public double? YaxisData { get; set; }
}
