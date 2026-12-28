namespace FootballManager.Infrastructure.Dtos.Matches;

/// <summary>The pitch a chart is drawn on (the game's TeamMatchVisualisationData).</summary>
internal sealed class BridgePitchDto
{
    public double? PitchLength { get; set; }
    public double? PitchWidth { get; set; }
}
