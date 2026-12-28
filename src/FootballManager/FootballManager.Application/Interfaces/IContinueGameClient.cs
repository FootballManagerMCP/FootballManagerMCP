using FootballManager.Domain.Continuing;

namespace FootballManager.Application.Interfaces;

public interface IContinueGameClient
{
    /// <summary>The name of the save open in the game.</summary>
    Task<string?> GetSaveAsync(CancellationToken cancellationToken = default);

    Task<ContinueState> GetStateAsync(CancellationToken cancellationToken = default);

    /// <summary>The match screen is up: the button takes the match on from there, not the calendar.</summary>
    Task<bool> IsMatchOnScreenAsync(CancellationToken cancellationToken = default);

    /// <summary>Presses the Continue button, as a click does. What it did shows in the state afterwards.</summary>
    Task PressAsync(CancellationToken cancellationToken = default);
}
