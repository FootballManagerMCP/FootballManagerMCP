namespace FootballManager.Api.Responses.Tactics.Opposition;

public class OppositionPositionResponse
{
    /// <summary>FM's position code, e.g. "AML".</summary>
    public string? Position { get; set; }

    public required OppositionInstructionSetResponse Instructions { get; set; }
}
