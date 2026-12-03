using System.Text.Json.Serialization;
using FootballManager.Infrastructure.Constants;

namespace FootballManager.Infrastructure.Dtos.Players;

/// <summary>A player's Medical Centre figures.</summary>
internal sealed class BridgeFitnessDto
{
    [JsonPropertyName(GameConstants.UniqueId)]
    public int? Id { get; set; }

    [JsonPropertyName(GameConstants.Name)]
    public string? Name { get; set; }

    [JsonPropertyName(PreparationConstants.Condition)]
    public int? Condition { get; set; }

    [JsonPropertyName(PreparationConstants.ConditionLabel)]
    public string? ConditionLabel { get; set; }

    [JsonPropertyName(PreparationConstants.Sharpness)]
    public int? Sharpness { get; set; }

    [JsonPropertyName(PreparationConstants.SharpnessLabel)]
    public string? SharpnessLabel { get; set; }

    [JsonPropertyName(PreparationConstants.Fatigue)]
    public int? Fatigue { get; set; }

    [JsonPropertyName(PreparationConstants.MatchLoad)]
    public string? MatchLoadDescription { get; set; }

    [JsonPropertyName(PreparationConstants.InjuryRisk)]
    public int? OverallInjuryRisk { get; set; }

    [JsonPropertyName(PreparationConstants.InjuryRiskReason)]
    public string? InjuryRiskFactorReason { get; set; }

    [JsonPropertyName(PreparationConstants.InjuryRiskNote)]
    public string? InjuryRiskOverview { get; set; }

    [JsonPropertyName(PreparationConstants.IsInjured)]
    public bool? IsInjured { get; set; }

    [JsonPropertyName(PreparationConstants.CurrentInjury)]
    public BridgeInjuryDto? CurrentInjury { get; set; }

    [JsonPropertyName(PreparationConstants.InjuryIsRecurring)]
    public bool? CurrentInjuryIsRecurring { get; set; }
}

/// <summary>A player's current injury; IsActive is false when there is none.</summary>
internal sealed class BridgeInjuryDto
{
    public bool? IsActive { get; set; }
    public string? InjuryDescription { get; set; }
    public string? InjuryCauseString { get; set; }
    public string? InjuryReceivedTypeString { get; set; }
    public string? InjuryDate { get; set; }
    public int? InjuryReturnDays { get; set; }
    public string? InjuryDurationLong { get; set; }
    public string? InjuryReturnMinutesRecommendedForNextMatch { get; set; }
}
