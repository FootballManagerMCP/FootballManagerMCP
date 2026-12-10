namespace FootballManager.Domain.Matches;

/// <summary>
/// A moment of a watched match where spells can start: the first look, and every look that saw changes. It holds the
/// numbers so far, and how many of the log's changes, in order, were seen then.
/// </summary>
public class MatchMark
{
    public string? Clock { get; set; }
    public string? Period { get; set; }
    public int ChangeCount { get; set; }

    /// <summary>Null when the game didn't give them.</summary>
    public MatchNumbers? Numbers { get; set; }
}
