using System.Text.Json.Serialization;

namespace FootballManager.Infrastructure.Dtos.SetPieces;

internal sealed class BridgeRoutineJobDto
{
    public BridgeReferenceDto? Player { get; set; }

    [JsonPropertyName("SetPieceInstruction")]
    public BridgeLabelDto? Job { get; set; }
}
