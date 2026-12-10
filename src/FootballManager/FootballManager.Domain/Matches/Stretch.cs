namespace FootballManager.Domain.Matches;

/// <summary>
/// A spell in the making (see <see cref="MatchSpells"/>): where it starts and ends, the changes that opened it, how many
/// of the log's changes were made once they were, and changes made late in it.
/// </summary>
internal sealed record Stretch(MatchMark Start, MatchMark End, List<TacticalChange> Opening, int Applied, List<TacticalChange> Late)
{
    public double? Minutes =>
        MatchClock.Minutes(Start.Clock) is { } from && MatchClock.Minutes(End.Clock) is { } to && to >= from ? to - from : null;

    public bool IsShort => Minutes < MatchSpells.ShortestMinutes;
}
