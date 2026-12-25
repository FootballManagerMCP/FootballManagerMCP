namespace FootballManager.Api.Responses.Matches;

/// <summary>Where one player was during a match, as coarse grids.</summary>
public class PlayerHeatMapResponse
{
    public int? PlayerId { get; set; }
    public string? Name { get; set; }
    public List<List<int>>? Overall { get; set; }
    public List<List<int>>? InPossession { get; set; }
    public List<List<int>>? OutOfPossession { get; set; }
}
