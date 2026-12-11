namespace FootballManager.Api.Responses.Players;

/// <summary>A player's registration status (Registered, Unregistered, Exempt) in one competition.</summary>
public class PlayerRegistrationResponse
{
    public int CompetitionId { get; set; }
    public required string Competition { get; set; }
    public required string Status { get; set; }
}
