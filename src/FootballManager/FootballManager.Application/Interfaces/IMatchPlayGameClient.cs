using FootballManager.Domain.Matches.Playing;

namespace FootballManager.Application.Interfaces;

/// <summary>
/// Takes the user through their match. Throws <see cref="Exceptions.GameUnavailableException"/> when the game can't be
/// reached and <see cref="Exceptions.GameRejectedException"/> when it refuses.
/// </summary>
public interface IMatchPlayGameClient
{
    /// <summary>Where the match stands now.</summary>
    Task<MatchStanding> GetStandingAsync(CancellationToken cancellationToken = default);

    /// <summary>Answers yes to the game's last question about the team, which takes the user into the match.</summary>
    Task ConfirmTeamAsync(CancellationToken cancellationToken = default);

    /// <summary>Closes the match's tactics screen, confirming the changes made; the match goes on when it was held for it.</summary>
    Task CloseTacticsScreenAsync(CancellationToken cancellationToken = default);

    /// <summary>Makes the match play or pause, if it isn't already. Says which it does now.</summary>
    Task<bool> SetPlayingAsync(bool playing, CancellationToken cancellationToken = default);
}
