using System.Text.Json.Serialization;
using FootballManager.Infrastructure.Constants;

namespace FootballManager.Infrastructure.Dtos.Continuing;

/// <summary>The Continue button's state, as the game's key.</summary>
internal sealed class BridgeContinueDto
{
    [JsonPropertyName(ContinueConstants.State)]
    public string? State { get; set; }
}
