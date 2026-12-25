namespace FootballManager.Api.Responses.Matches;

/// <summary>A player on the average positions and pass map.</summary>
public class ChartPlayerResponse
{
    public int? PlayerId { get; set; }
    public string? Name { get; set; }
    public int? SquadNumber { get; set; }
    public PitchPointResponse? Average { get; set; }
    public PitchPointResponse? InPossession { get; set; }
    public PitchPointResponse? OutOfPossession { get; set; }

    /// <summary>Passes made to and received from the others of the eleven.</summary>
    public int? Passes { get; set; }
    public int? PassCompletion { get; set; }
}
