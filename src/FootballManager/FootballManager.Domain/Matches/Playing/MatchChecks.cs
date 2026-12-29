namespace FootballManager.Domain.Matches.Playing;

/// <summary>
/// When a match is stopped to look at it: a quarter of an hour after the last look at the latest, on a five-minute mark,
/// but not when the period ends by then anyway.
/// </summary>
public static class MatchChecks
{
    private const int Every = 15;
    private const int Mark = 5;

    // Extra time isn't here: its periods get their regular checks.
    private static readonly Dictionary<string, int> PeriodEnds = new() { ["FirstHalf"] = 45, ["SecondHalf"] = 90 };

    /// <summary>The minute of the next regular check; null when the period ends first.</summary>
    public static int? NextAfter(double minute, string? period)
    {
        var next = (int)Math.Floor((minute + Every) / Mark) * Mark;

        return period is not null && PeriodEnds.TryGetValue(period, out var end) && next >= end ? null : next;
    }
}
