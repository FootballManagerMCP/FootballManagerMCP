namespace FootballManager.Api.Responses.Tactics.Opposition;

/// <summary>The options set, by key; null is none.</summary>
public class OppositionInstructionSetResponse
{
    public string? TightMarking { get; set; }
    public string? TriggerPress { get; set; }
    public string? Tackling { get; set; }
    public string? ShowOntoFoot { get; set; }
}
