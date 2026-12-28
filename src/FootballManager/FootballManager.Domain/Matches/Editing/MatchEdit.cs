using FootballManager.Domain.Tactics.Editing;

namespace FootballManager.Domain.Matches.Editing;

/// <summary>A change to the match being played: the steps it takes, in order, and what they did or would do.</summary>
public class MatchEdit
{
    public string? Opponent { get; set; }

    /// <summary>The match clock when the change was planned, e.g. "63:12".</summary>
    public string? Clock { get; set; }

    /// <summary>The game's key for the part of the match, e.g. "SecondHalf".</summary>
    public string? Period { get; set; }

    /// <summary>False for a dry run, which only plans.</summary>
    public bool Applied { get; set; }

    public List<TacticEditStep> Steps { get; set; } = [];
    public List<string> Notes { get; set; } = [];
}
