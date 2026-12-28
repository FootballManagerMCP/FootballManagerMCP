using System.Text.Json.Serialization;
using FootballManager.Infrastructure.Constants;

namespace FootballManager.Infrastructure.Dtos.SetPieces;

internal sealed class BridgeSquadNameDto
{
    [JsonPropertyName(GameConstants.Name)]
    public string? Name { get; set; }
}
