namespace FootballManager.Domain.Players;

/// <summary>The squad of the user's first team, or of another of their club's teams, read live from the running game.</summary>
public class Squad
{
    public required string TeamName { get; set; }
    /// <summary>The club's teams whose squad can be read, the first team included.</summary>
    public List<ClubTeam> ClubTeams { get; set; } = [];

    public List<Player> Players { get; set; } = [];
    public List<CompetitionRegistration> Registrations { get; set; } = [];

    /// <summary>True when hidden data was asked for but the game masked all of it (no In-Game Editor).</summary>
    public bool HiddenDataMasked { get; set; }
}
