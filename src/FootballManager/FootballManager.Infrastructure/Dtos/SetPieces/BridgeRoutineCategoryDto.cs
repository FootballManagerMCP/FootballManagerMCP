using System.Text.Json.Serialization;

namespace FootballManager.Infrastructure.Dtos.SetPieces;

/// <summary>A group of a routine's jobs. A throw-in's list holds players instead, without this property.</summary>
internal sealed class BridgeRoutineCategoryDto
{
    [JsonPropertyName("SetPieceCategoryInstructionList")]
    public List<BridgeRoutineJobDto>? Jobs { get; set; }
}
