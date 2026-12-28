using System.Text.Json.Serialization;
using FootballManager.Infrastructure.Constants;

namespace FootballManager.Infrastructure.Dtos.SetPieces;

/// <summary>The team's set pieces, without their routines.</summary>
internal sealed class BridgeSetPiecesDto
{
    [JsonPropertyName(SetPieceConstants.HaveBeenCreated)]
    public bool? HaveBeenCreated { get; set; }

    [JsonPropertyName(SetPieceConstants.RoutinesBy)]
    public string? RoutinesBy { get; set; }

    [JsonPropertyName(SetPieceConstants.PlayersBy)]
    public string? PlayersBy { get; set; }

    [JsonPropertyName(SetPieceConstants.TakersBy)]
    public string? TakersBy { get; set; }

    [JsonPropertyName(SetPieceConstants.PenaltyTakers)]
    public List<BridgePenaltyTakerDto>? PenaltyTakers { get; set; }
}
