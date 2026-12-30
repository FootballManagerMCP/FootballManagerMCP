namespace FootballManager.Domain.Tactics.Opposition;

/// <summary>The option of each opposition instruction, by key. Null is none.</summary>
public class OppositionInstructionSet
{
    public string? TightMarking { get; set; }
    public string? TriggerPress { get; set; }
    public string? Tackling { get; set; }
    public string? ShowOntoFoot { get; set; }

    public string? For(OppositionInstruction instruction)
    {
        return instruction switch
        {
            OppositionInstruction.TightMarking => TightMarking,
            OppositionInstruction.TriggerPress => TriggerPress,
            OppositionInstruction.Tackling => Tackling,
            _ => ShowOntoFoot
        };
    }
}
