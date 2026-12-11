namespace FootballManager.Domain.Players;

/// <summary>A squad player's registration status in a competition.</summary>
public class PlayerRegistration
{
    public int CompetitionId { get; set; }
    public required string Competition { get; set; }
    public RegistrationStatus Status { get; set; }
}
