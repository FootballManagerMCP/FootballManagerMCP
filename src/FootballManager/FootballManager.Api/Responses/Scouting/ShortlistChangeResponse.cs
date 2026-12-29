namespace FootballManager.Api.Responses.Scouting;

public class ShortlistChangeResponse
{
    public required string Name { get; set; }
    public bool Applied { get; set; }
    public List<ShortlistResponse> Shortlists { get; set; } = [];
}
