using System.Text.Json.Serialization;
using FootballManager.Infrastructure.Constants;

namespace FootballManager.Infrastructure.Dtos.SetPieces;

internal sealed class BridgeRoutineJobDto
{
    public BridgeReferenceDto? Player { get; set; }

    [JsonPropertyName("SetPieceInstruction")]
    public BridgeLabelDto? Job { get; set; }

    /// <summary>Their labels only come when the list is read by its own path: read with the routine, they lie too deep.</summary>
    [JsonPropertyName(SetPieceConstants.JobOptions)]
    public List<BridgeRoutineJobOptionDto>? Options { get; set; }
}
