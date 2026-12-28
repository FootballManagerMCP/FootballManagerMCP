using System.Text.Json.Serialization;
using FootballManager.Infrastructure.Constants;

namespace FootballManager.Infrastructure.Dtos.SetPieces;

internal sealed class BridgeWizardAnswerDto
{
    [JsonPropertyName(SetPieceConstants.AnswerId)]
    public int Id { get; set; }

    [JsonPropertyName(SetPieceConstants.IsStaffPreference)]
    public bool IsStaffPreference { get; set; }
}
