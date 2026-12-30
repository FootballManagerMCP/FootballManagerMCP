namespace FootballManager.Domain.Tactics.Opposition;

/// <summary>The instructions set for whoever plays a position against the user's team.</summary>
public class OppositionPosition
{
    public TacticalPosition? Position { get; set; }
    public OppositionInstructionSet Instructions { get; set; } = new();
}
