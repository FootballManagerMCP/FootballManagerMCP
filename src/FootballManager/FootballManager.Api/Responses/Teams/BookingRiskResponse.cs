namespace FootballManager.Api.Responses.Teams;

public class BookingRiskResponse
{
    public int? PlayerId { get; set; }
    public string? Name { get; set; }
    public string? Scope { get; set; }
    public int? YellowCards { get; set; }
    public int? BanThreshold { get; set; }
    public string? Description { get; set; }
    public BanMatchResponse? NextMatchAtRisk { get; set; }
}
