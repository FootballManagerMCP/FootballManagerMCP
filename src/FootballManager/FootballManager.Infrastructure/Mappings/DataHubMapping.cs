using FootballManager.Domain.Teams;
using FootballManager.Infrastructure.Dtos.Teams;

namespace FootballManager.Infrastructure.Mappings;

// The Data Hub's performance graphs and key findings.
internal static class DataHubMapping
{
    private const int Decimals = 2;

    /// <summary>A performance graph; null when the game has none (no graph type).</summary>
    public static PerformanceArea? Area(BridgeObservationDto? visual)
    {
        if (string.IsNullOrWhiteSpace(visual?.GraphType))
        {
            return null;
        }

        return new PerformanceArea
        {
            Area = visual.GraphType,
            Summary = visual.PerformanceSummaryExtended,
            TimeFrame = visual.TimeFrame,
            Stats = Stats(visual.DataPointList)
        };
    }

    /// <summary>The analyst's findings; the game pads the list with empty records, which are left out.</summary>
    public static List<KeyFinding> Findings(IEnumerable<BridgeKeyFindingDto>? records)
    {
        return (records ?? [])
            .Select(record => record.ObservationData)
            .Where(data => !string.IsNullOrWhiteSpace(data?.GraphType))
            .Select(data => new KeyFinding
            {
                Topic = data!.GraphType!,
                Summary = data.PerformanceSummaryExtended,
                Stats = Stats(data.DataPointList)
            })
            .ToList();
    }

    private static List<DataHubStat> Stats(IEnumerable<BridgeDataPointDto>? points)
    {
        return (points ?? [])
            .Where(point => !string.IsNullOrWhiteSpace(point.StatNameLabel))
            .Select(point => new DataHubStat
            {
                Name = point.StatNameLabel!,
                ShortName = point.StatNameLabelShort,
                Value = Round(point.SubjectStatValue),
                Average = Round(point.ComparisonStatValue),
                Min = Round(point.MinStatValue),
                Max = Round(point.MaxStatValue),
                LowerIsBetter = point.IsNegativeVariableType ?? false
            })
            .ToList();
    }

    private static double? Round(double? value) => value is null ? null : Math.Round(value.Value, Decimals);
}
