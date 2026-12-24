using FootballManager.Domain.Matches;

namespace FootballManager.Api.Responses.Teams;

public class BanMatchResponse
{
    public DateOnly Date { get; set; }
    public string? Competition { get; set; }
    public int? OpponentId { get; set; }
    public string? Opponent { get; set; }
    public Venue Venue { get; set; }
}
