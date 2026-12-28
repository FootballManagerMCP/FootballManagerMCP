namespace FootballManager.Infrastructure.Dtos.Continuing;

/// <summary>The plugin's answer to a press of the Continue button, or to its dry run.</summary>
internal sealed class BridgeContinuePressDto
{
    public bool? InMatch { get; set; }
}
