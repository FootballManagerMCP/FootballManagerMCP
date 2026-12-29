using System.Text.Json.Serialization;
using FootballManager.Infrastructure.Constants;

namespace FootballManager.Infrastructure.Dtos.Matches;

/// <summary>Whether the match on screen is being played, as its play button shows it.</summary>
internal sealed class BridgeMatchPlayingDto
{
    [JsonPropertyName(MatchPlayConstants.IsPlaying)]
    public bool? IsPlaying { get; set; }

    [JsonPropertyName(MatchPlayConstants.TacticsForcedOpen)]
    public bool? IsTacticsScreenForced { get; set; }
}
