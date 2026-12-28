namespace FootballManager.Domain.Matches.Editing;

/// <summary>
/// What to change in the user's match while it's being played, by key. Anything left out stays as it is. The changes go
/// to the match's copy of the tactic, never to the tactic slot.
/// </summary>
public class MatchChanges
{
    public string? Mentality { get; set; }

    /// <summary>Team instruction key to option key; the others keep their options.</summary>
    public Dictionary<string, string> TeamInstructions { get; set; } = [];

    /// <summary>Made together, as the match screen confirms them together.</summary>
    public List<SubstitutionChange> Substitutions { get; set; } = [];
}
