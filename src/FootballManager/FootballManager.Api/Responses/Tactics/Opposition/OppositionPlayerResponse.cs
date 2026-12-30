namespace FootballManager.Api.Responses.Tactics.Opposition;

public class OppositionPlayerResponse
{
    public int PlayerId { get; set; }
    public string? Name { get; set; }

    /// <summary>FM's position code, e.g. "AML".</summary>
    public string? Position { get; set; }

    /// <summary>False when the instructions of his position apply to him instead of his own.</summary>
    public bool UsesOwnInstructions { get; set; }

    public required OppositionInstructionSetResponse Instructions { get; set; }
}
