namespace FootballManager.Domain.Tactics.Opposition;

/// <summary>The opposition instructions for the next match: the expected eleven's own, and those per position.</summary>
public class OppositionInstructions
{
    public List<OppositionPlayer> Players { get; set; } = [];
    public List<OppositionPosition> Positions { get; set; } = [];
}
