namespace FootballManager.Api.Requests.Tactics.Opposition;

/// <summary>What to set for one opponent. An instruction left out keeps its option; "None" clears it.</summary>
public class OppositionPlayerChangeRequest
{
    public int PlayerId { get; set; }

    /// <summary>Always, Never or None.</summary>
    public string? TightMarking { get; set; }

    /// <summary>Always, Never or None.</summary>
    public string? TriggerPress { get; set; }

    /// <summary>Easy, Normal, Hard or None.</summary>
    public string? Tackling { get; set; }

    /// <summary>LeftFoot, RightFoot, WeakerFoot or None.</summary>
    public string? ShowOntoFoot { get; set; }
}
