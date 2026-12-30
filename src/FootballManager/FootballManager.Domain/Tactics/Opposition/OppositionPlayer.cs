namespace FootballManager.Domain.Tactics.Opposition;

/// <summary>A player the next opponent is expected to start, with the instructions set for him.</summary>
public class OppositionPlayer
{
    /// <summary>The player's FM id.</summary>
    public int PlayerId { get; set; }

    public string? Name { get; set; }

    /// <summary>His place in the opponent's expected line-up.</summary>
    public int Index { get; set; }

    /// <summary>FM's position code, e.g. "AML".</summary>
    public TacticalPosition? Position { get; set; }

    /// <summary>
    /// Whether he has instructions of his own, as the screen's switch says; otherwise those of his position apply to him.
    /// </summary>
    public bool UsesOwnInstructions { get; set; }

    public OppositionInstructionSet Instructions { get; set; } = new();
}
