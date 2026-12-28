using FootballManager.Domain.Matches;

namespace FootballManager.Domain.Teams;

/// <summary>The match a ban or a booking risk points to, seen from the player's team.</summary>
public class BanMatch
{
    public DateOnly Date { get; set; }
    public string? Competition { get; set; }
    public int? OpponentId { get; set; }
    public string? Opponent { get; set; }
    public Venue Venue { get; set; }
}
