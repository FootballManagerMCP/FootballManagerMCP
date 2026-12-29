namespace FootballManager.Infrastructure.Dtos.Matches;

/// <summary>The plugin's answer to playing or pausing the match: which of the two it does now.</summary>
internal sealed class BridgeMatchPlaybackDto
{
    public bool? Playing { get; set; }
}
