namespace FootballManager.Domain.Players;

/// <summary>A team of the user's club: the first team, the reserves, a youth side.</summary>
public class ClubTeam
{
    public required int Id { get; set; }
    public string? Name { get; set; }

    /// <summary>Its place in the club's own list of teams, from 0.</summary>
    public int Index { get; set; }

    /// <summary>True for the team the user manages.</summary>
    public bool IsUsersTeam { get; set; }
}
