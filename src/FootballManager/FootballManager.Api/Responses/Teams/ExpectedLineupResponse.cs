namespace FootballManager.Api.Responses.Teams;

public class ExpectedLineupResponse
{
    public int TeamId { get; set; }
    public string TeamName { get; set; } = string.Empty;
    public string? Formation { get; set; }
    public string? Summary { get; set; }
    public List<ExpectedPlayerResponse> Players { get; set; } = [];
}

public class ExpectedPlayerResponse
{
    public int? PlayerId { get; set; }
    public string? Name { get; set; }
    public string? Position { get; set; }
    public string? Role { get; set; }
    public string? Duty { get; set; }
    public string? OutOfPossessionRole { get; set; }
    public string? OutOfPossessionDuty { get; set; }
}
