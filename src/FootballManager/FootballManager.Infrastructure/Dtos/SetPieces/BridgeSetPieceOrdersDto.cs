using System.Text.Json.Serialization;
using FootballManager.Infrastructure.Constants;

namespace FootballManager.Infrastructure.Dtos.SetPieces;

/// <summary>The orders the set piece screen shows for one set piece and one foot; those not asked for are null.</summary>
internal sealed class BridgeSetPieceOrdersDto
{
    [JsonPropertyName(SetPieceConstants.TakersBy)]
    public string? TakersBy { get; set; }

    [JsonPropertyName(SetPieceConstants.PlayersBy)]
    public string? PlayersBy { get; set; }

    [JsonPropertyName(SetPieceConstants.Takers)]
    public List<BridgeSetPieceOrderRowDto>? Takers { get; set; }

    [JsonPropertyName(SetPieceConstants.JobGroups)]
    public List<BridgeSetPieceOrderRowDto>? JobGroups { get; set; }

    [JsonPropertyName(SetPieceConstants.PenaltyTakers)]
    public List<BridgeSetPieceOrderRowDto>? PenaltyTakers { get; set; }

    [JsonPropertyName(SetPieceConstants.InTheBox)]
    public List<BridgeRoutineCategoryDto>? InTheBox { get; set; }

    [JsonPropertyName(SetPieceConstants.OutOfTheBox)]
    public List<BridgeRoutineCategoryDto>? OutOfTheBox { get; set; }
}
