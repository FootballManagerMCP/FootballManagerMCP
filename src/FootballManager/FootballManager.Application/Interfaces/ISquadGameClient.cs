using FootballManager.Domain.Players;

namespace FootballManager.Application.Interfaces;

/// <summary>Reads the squad from the running game. Throws <see cref="Exceptions.GameUnavailableException"/> when it can't.</summary>
public interface ISquadGameClient
{
    /// <summary>The teams of the user's club, the first team included; none for the manager of a national team only.</summary>
    Task<List<ClubTeam>> GetClubTeamsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the squad of the user's first team, or of <paramref name="team"/> when it's given, with the given <paramref name="attributes"/> for each player, plus current
    /// and potential ability when <paramref name="includeAbility"/> is set and this season's numbers when
    /// <paramref name="includeStats"/> is, and each player's contract, squad status, loan and promises when
    /// <paramref name="includeContract"/> is. Only what is asked for is fetched.
    /// </summary>
    Task<Squad> GetSquadAsync(
        IReadOnlyCollection<AttributeDefinition> attributes,
        bool includeAbility,
        bool includeStats,
        bool includeContract,
        ClubTeam? team = null,
        CancellationToken cancellationToken = default);
}
