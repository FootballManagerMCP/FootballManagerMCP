using System.Text.Json.Serialization;
using FootballManager.Infrastructure.Constants;

namespace FootballManager.Infrastructure.Dtos.Teams;

/// <summary>A team's goal analysis, as its team report reads it.</summary>
internal sealed class BridgeGoalAnalysisDto
{
    [JsonPropertyName(GameConstants.Name)]
    public string? Name { get; set; }

    [JsonPropertyName(PreparationConstants.GoalsScored)]
    public BridgeGoalDataDto? GoalsScored { get; set; }

    [JsonPropertyName(PreparationConstants.GoalsConceded)]
    public BridgeGoalDataDto? GoalsConceded { get; set; }

    [JsonPropertyName(PreparationConstants.AssistsScored)]
    public BridgeAssistDataDto? AssistsScored { get; set; }

    [JsonPropertyName(PreparationConstants.AssistsConceded)]
    public BridgeAssistDataDto? AssistsConceded { get; set; }

    [JsonPropertyName(PreparationConstants.ScorerPositions)]
    public Dictionary<string, double>? ScorerPositions { get; set; }

    [JsonPropertyName(PreparationConstants.ConcederPositions)]
    public Dictionary<string, double>? ConcederPositions { get; set; }
}

internal sealed class BridgeGoalDataDto
{
    /// <summary>Goals per shot location, keyed "Location…".</summary>
    public Dictionary<string, BridgeShotLocationDto>? ShotLocationPitch { get; set; }

    /// <summary>Goals per period, keyed e.g. "OneToFifteenMinutes".</summary>
    public Dictionary<string, BridgeDisplayValueDto>? GoalTimes { get; set; }

    public List<BridgeLabelCountDto>? ShotTypeList { get; set; }
    public List<string>? SummaryStrings { get; set; }
}

internal sealed class BridgeShotLocationDto
{
    public double? SubjectStatValue { get; set; }
}

internal sealed class BridgeDisplayValueDto
{
    public double? DisplayValue { get; set; }
}

internal sealed class BridgeLabelCountDto
{
    public string? DisplayValue { get; set; }
    public double? PropertyValue { get; set; }
}

internal sealed class BridgeAssistDataDto
{
    /// <summary>Assists per location, keyed "AssistLocation…".</summary>
    public Dictionary<string, double>? AssistLocations { get; set; }

    public List<BridgeLabelCountDto>? AssistTypeDataList { get; set; }
    public List<string>? SummaryStrings { get; set; }
}

/// <summary>The team report's set-piece analysis: one graph per topic, each with the game's written finding.</summary>
internal sealed class BridgeSetPieceAnalysisDto
{
    [JsonPropertyName(PreparationConstants.SetPieceAnalysis)]
    public List<BridgeSetPieceGraphDto>? Graphs { get; set; }
}

internal sealed class BridgeSetPieceGraphDto
{
    public string? GraphType { get; set; }
    public BridgeSetPieceObservationDto? ObservationData { get; set; }
}

internal sealed class BridgeSetPieceObservationDto
{
    public string? PerformanceSummary { get; set; }
    public string? PerformanceSummaryExtended { get; set; }
}
