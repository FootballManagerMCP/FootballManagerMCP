namespace FootballManager.Domain.Tactics.Opposition;

/// <summary>What to set for one opponent. An instruction left null keeps its option; "None" clears it.</summary>
public class OppositionPlayerChange
{
    public int PlayerId { get; set; }
    public OppositionInstructionSet Instructions { get; set; } = new();
}
