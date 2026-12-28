using System.Text.Json.Serialization;
using FootballManager.Infrastructure.Constants;

namespace FootballManager.Infrastructure.Dtos.SetPieces;

internal sealed class BridgeRoutineValuesDto
{
    [JsonPropertyName(SetPieceConstants.Routine)]
    public BridgeRoutineDto? Routine { get; set; }
}
