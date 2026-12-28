using System.Text.Json.Serialization;
using FootballManager.Infrastructure.Constants;

namespace FootballManager.Infrastructure.Dtos.SetPieces;

/// <summary>Where the set piece wizard stands.</summary>
internal sealed class BridgeWizardDto
{
    [JsonPropertyName(SetPieceConstants.HasStarted)]
    public bool? HasStarted { get; set; }

    /// <summary>The team has a tactic with a full lineup, which the wizard needs.</summary>
    [JsonPropertyName(SetPieceConstants.HasFullTactic)]
    public bool? HasFullTactic { get; set; }

    /// <summary>The question's place among them all, from 1.</summary>
    [JsonPropertyName(SetPieceConstants.Question)]
    public int? Question { get; set; }

    [JsonPropertyName(SetPieceConstants.IsLastQuestion)]
    public bool? IsLastQuestion { get; set; }

    [JsonPropertyName(SetPieceConstants.AnswerList)]
    public List<BridgeWizardAnswerDto>? Answers { get; set; }
}
