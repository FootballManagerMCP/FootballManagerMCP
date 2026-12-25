namespace FootballManager.Infrastructure.Dtos.Matches;

internal sealed class BridgePassCombinationDto
{
    public BridgeReferenceDto? Player { get; set; }

    /// <summary>The line's thickness, 0 to 1 between the team's weakest and strongest links.</summary>
    public double? PassMapSize { get; set; }
}
