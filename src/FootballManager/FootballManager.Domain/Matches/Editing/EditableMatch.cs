using FootballManager.Domain.Tactics.Editing;

namespace FootballManager.Domain.Matches.Editing;

/// <summary>The user's match being played, as a change to it plans from it.</summary>
public class EditableMatch
{
    public string? Opponent { get; set; }

    /// <summary>The match clock as the match screen shows it, e.g. "49:25".</summary>
    public string? Clock { get; set; }

    /// <summary>The game's key for the part of the match, e.g. "FirstHalf", "HalfTime".</summary>
    public string? Period { get; set; }

    public string? Mentality { get; set; }
    public List<TacticOption> Mentalities { get; set; } = [];

    /// <summary>
    /// The team instructions with the option the match is being played with; empty when the game doesn't have its list
    /// yet, which it only builds once its tactics screen has been opened.
    /// </summary>
    public List<TeamInstructionOptions> TeamInstructions { get; set; } = [];

    /// <summary>The user's matchday squad, starters then substitutes.</summary>
    public List<MatchPlace> Places { get; set; } = [];
}
