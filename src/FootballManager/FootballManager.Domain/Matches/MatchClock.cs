using System.Globalization;

namespace FootballManager.Domain.Matches;

/// <summary>The match clock as the match screen shows it: minutes and seconds played, e.g. "63:12".</summary>
public static class MatchClock
{
    /// <summary>The minutes played at <paramref name="clock"/>, e.g. 63.2; null for a clock that doesn't read so.</summary>
    public static double? Minutes(string? clock)
    {
        var parts = clock?.Split(':');

        if (parts is not { Length: 2 }
            || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var minutes)
            || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var seconds))
        {
            return null;
        }

        return minutes + seconds / 60.0;
    }
}
