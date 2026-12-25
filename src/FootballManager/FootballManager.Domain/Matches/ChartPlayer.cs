namespace FootballManager.Domain.Matches;

/// <summary>A player on the average positions and pass map.</summary>
public class ChartPlayer
{
    public int? PlayerId { get; set; }
    public string? Name { get; set; }
    public int? SquadNumber { get; set; }
    public PitchPoint? Average { get; set; }
    public PitchPoint? InPossession { get; set; }
    public PitchPoint? OutOfPossession { get; set; }

    /// <summary>Passes made to and received from the others of the eleven.</summary>
    public int? Passes { get; set; }
    public int? PassCompletion { get; set; }
}
