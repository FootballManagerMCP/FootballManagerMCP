using System.Text.Json.Serialization;
using FootballManager.Infrastructure.Constants;
using FootballManager.Infrastructure.Dtos.Tactics;

namespace FootballManager.Infrastructure.Dtos.Players;

/// <summary>One of a player's best places in a tactic slot, with how effective the game rates him there.</summary>
internal sealed class BridgeTacticalFitDto
{
    [JsonPropertyName(TacticConstants.FitInPossession)]
    public string? InPossession { get; set; }

    [JsonPropertyName(TacticConstants.FitOutOfPossession)]
    public string? OutOfPossession { get; set; }

    [JsonPropertyName(TacticConstants.SlotPlayerEffectiveness)]
    public BridgeRatingDto? Effectiveness { get; set; }
}
