using FootballManager.Domain.Tactics.Opposition;

namespace FootballManager.Domain.Tactics.Editing;

/// <summary>What a tactic held at one moment, as the edits that would set it again.</summary>
public class KeptTactic
{
    public required TacticChanges Tactic { get; set; }

    /// <summary>The opponents with instructions of their own.</summary>
    public List<OppositionPlayerChange> Opposition { get; set; } = [];
}
