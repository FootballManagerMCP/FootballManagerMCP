using System.Text.Json.Serialization;
using FootballManager.Infrastructure.Constants;

namespace FootballManager.Infrastructure.Dtos.Teams;

internal sealed class BridgeDataHubValuesDto
{
    [JsonPropertyName(PreparationConstants.KeyFindings)]
    public BridgeDataHubDto? KeyFindings { get; set; }
}

internal sealed class BridgeDataHubDto
{
    public string? PerformanceSummary { get; set; }
    public BridgeObservationDto? GeneralPerformanceVisual { get; set; }
    public BridgeObservationDto? OffensivePerformanceVisual { get; set; }
    public BridgeObservationDto? DefensivePerformanceVisual { get; set; }
    public List<BridgeKeyFindingDto>? SubjectRecordList { get; set; }
}

internal sealed class BridgeKeyFindingDto
{
    public BridgeObservationDto? ObservationData { get; set; }
}

internal sealed class BridgeObservationDto
{
    public string? GraphType { get; set; }
    public string? PerformanceSummaryExtended { get; set; }
    public string? TimeFrame { get; set; }
    public List<BridgeDataPointDto>? DataPointList { get; set; }
}

internal sealed class BridgeDataPointDto
{
    public string? StatNameLabel { get; set; }
    public string? StatNameLabelShort { get; set; }
    public bool? IsNegativeVariableType { get; set; }
    public double? SubjectStatValue { get; set; }
    public double? ComparisonStatValue { get; set; }
    public double? MinStatValue { get; set; }
    public double? MaxStatValue { get; set; }
}
