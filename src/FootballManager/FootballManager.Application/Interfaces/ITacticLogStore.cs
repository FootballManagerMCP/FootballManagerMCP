using FootballManager.Domain.Matches;

namespace FootballManager.Application.Interfaces;

/// <summary>
/// Keeps the tactic logs of the matches watched being played: the game keeps no record of the changes made during a
/// match, and its match record is gone at the final whistle.
/// </summary>
public interface ITacticLogStore
{
    Task SaveAsync(MatchTacticLog log, CancellationToken cancellationToken = default);

    /// <summary>The log of the team's match on <paramref name="date"/>, or null when it wasn't watched.</summary>
    Task<MatchTacticLog?> FindAsync(int teamId, DateOnly date, CancellationToken cancellationToken = default);
}
