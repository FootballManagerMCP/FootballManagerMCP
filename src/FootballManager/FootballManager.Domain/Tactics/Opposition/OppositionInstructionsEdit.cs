using FootballManager.Domain.Tactics.Editing;

namespace FootballManager.Domain.Tactics.Opposition;

/// <summary>An edit of opponents' instructions: the steps it takes, and what they did or would do.</summary>
public class OppositionInstructionsEdit
{
    /// <summary>False for a dry run, which only plans.</summary>
    public bool Applied { get; set; }

    public List<TacticEditStep> Steps { get; set; } = [];
}
