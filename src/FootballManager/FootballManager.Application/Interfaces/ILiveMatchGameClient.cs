using FootballManager.Domain.Matches;

namespace FootballManager.Application.Interfaces;

/// <summary>
/// Reads the user's match while it's being played. Throws <see cref="Exceptions.GameUnavailableException"/> when the
/// game can't be reached.
/// </summary>
public interface ILiveMatchGameClient
{
    /// <summary>The user's match as it stands, or null when none is being played.</summary>
    Task<LiveMatch?> GetLiveMatchAsync(CancellationToken cancellationToken = default);

    /// <summary>The tactic the user's match is being played with, as it stands, or null when none is being played.</summary>
    Task<LiveMatchTactic?> GetLiveTacticAsync(CancellationToken cancellationToken = default);

    /// <summary>The score and both teams' numbers so far, or null when no match is being played.</summary>
    Task<MatchNumbers?> GetLiveNumbersAsync(CancellationToken cancellationToken = default);
}
