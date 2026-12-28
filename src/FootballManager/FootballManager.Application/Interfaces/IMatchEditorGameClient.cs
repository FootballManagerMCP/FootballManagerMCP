using FootballManager.Domain.Matches.Editing;
using FootballManager.Domain.Tactics.Editing;

namespace FootballManager.Application.Interfaces;

/// <summary>
/// Changes the user's match while it's being played, by key (the game's English identifiers). Throws
/// <see cref="Exceptions.GameUnavailableException"/> when the game can't be reached, and
/// <see cref="Exceptions.GameRejectedException"/> when it refuses a write.
/// </summary>
public interface IMatchEditorGameClient
{
    /// <summary>The user's match as a change plans from it, or null when none is being played.</summary>
    Task<EditableMatch?> GetMatchAsync(CancellationToken cancellationToken = default);

    /// <summary>Only the matchday squad's places, to see where the players stand after a write.</summary>
    Task<List<MatchPlace>> GetPlacesAsync(CancellationToken cancellationToken = default);

    Task<WriteOutcome> SetMentalityAsync(string mentality, CancellationToken cancellationToken = default);

    Task<WriteOutcome> SetTeamInstructionAsync(string instruction, string option, CancellationToken cancellationToken = default);

    /// <summary>Takes off the player at each pair's first place and brings on the substitute at its second, together.</summary>
    Task SubstituteAsync(IReadOnlyCollection<(int Off, int On)> places, CancellationToken cancellationToken = default);
}
