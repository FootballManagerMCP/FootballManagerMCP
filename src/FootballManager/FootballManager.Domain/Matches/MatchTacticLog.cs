namespace FootballManager.Domain.Matches;

/// <summary>
/// The tactic of one of the user's matches as it was watched being played: as it stood at the first look, the changes
/// seen since, and as it stood at the last look. The game itself keeps no record of changes made during a match.
/// </summary>
public class MatchTacticLog
{
    public DateOnly Date { get; set; }

    /// <summary>The user's team.</summary>
    public int TeamId { get; set; }

    public string? Opponent { get; set; }

    /// <summary>The match clock at the first look, "00:00" from kick-off: changes made before it aren't known.</summary>
    public string? WatchedFrom { get; set; }

    /// <summary>The match clock at the last look.</summary>
    public string? WatchedUntil { get; set; }

    /// <summary>The game's key for the part of the match at the last look, e.g. "FullTime".</summary>
    public string? LastPeriod { get; set; }

    public MatchTactic Start { get; set; } = new();
    public MatchTactic Current { get; set; } = new();
    public List<TacticalChange> Changes { get; set; } = [];

    /// <summary>The numbers at the first look and at every look that saw changes, where spells start.</summary>
    public List<MatchMark> Marks { get; set; } = [];

    /// <summary>The last look was at the final whistle, or at the shoot-out after it.</summary>
    public bool WatchedToTheEnd => LastPeriod is FullTime or Penalties;

    private const string FullTime = "FullTime";
    private const string Penalties = "Penalties";

    public static MatchTacticLog Begin(DateOnly date, LiveMatchTactic look)
    {
        return new MatchTacticLog
        {
            Date = date,
            TeamId = look.TeamId,
            Opponent = look.Opponent,
            WatchedFrom = look.Clock,
            WatchedUntil = look.Clock,
            Start = look.Tactic,
            Current = look.Tactic
        };
    }

    /// <summary>Takes a new look at the match, recording what changed since the last one.</summary>
    public List<TacticalChange> Record(LiveMatchTactic look)
    {
        var now = look.Tactic.WithGapsFrom(Current);
        var changes = now.ChangesFrom(Current, look.Clock, look.Period);

        Changes.AddRange(changes);
        Current = now;
        WatchedUntil = look.Clock;
        LastPeriod = look.Period;
        return changes;
    }

    /// <summary>
    /// Marks a look where spells can start, with the numbers then and how many changes it saw. Looks at the same clock (a
    /// paused match) make one mark.
    /// </summary>
    public void Mark(string? clock, string? period, MatchNumbers? numbers, int changeCount)
    {
        if (Marks.Count > 0 && Marks[^1].Clock == clock)
        {
            Marks[^1].ChangeCount += changeCount;
            return;
        }

        Marks.Add(new MatchMark { Clock = clock, Period = period, Numbers = numbers, ChangeCount = changeCount });
    }
}
