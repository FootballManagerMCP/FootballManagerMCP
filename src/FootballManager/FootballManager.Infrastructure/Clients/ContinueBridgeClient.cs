using FootballManager.Application.Interfaces;
using FootballManager.Domain.Continuing;
using FootballManager.Infrastructure.Constants;
using FootballManager.Infrastructure.Dtos.Continuing;
using FootballManager.Infrastructure.Dtos.Messages;
using FootballManager.Infrastructure.Dtos.Status;

namespace FootballManager.Infrastructure.Clients;

// The game's Continue button through the plugin, which raises the event a click on it raises.
internal sealed class ContinueBridgeClient(GameBridge bridge) : IContinueGameClient
{
    public async Task<string?> GetSaveAsync(CancellationToken cancellationToken = default)
    {
        return (await bridge.GetJsonAsync<BridgeSessionDto>(ContinueConstants.Session, cancellationToken)).LoadedSave;
    }

    public async Task<ContinueState> GetStateAsync(CancellationToken cancellationToken = default)
    {
        var button = bridge.GetRecordAsync<BridgeContinueDto>(
            BridgeQuery.FromContinueButton().Props([ContinueConstants.State]), cancellationToken);
        var game = bridge.GetRecordAsync<BridgeGameStateDto>(
            BridgeQuery.FromGame().Props([PreparationConstants.CurrentGameDate, PreparationConstants.GameProcessing]), cancellationToken);
        var unread = bridge.GetRecordAsync<BridgeUnreadCountDto>(
            BridgeQuery.FromHuman().WithHumanAndTeam().Props([InboxConstants.UnreadCount]), cancellationToken);

        await Task.WhenAll(button, game, unread);

        var state = (await button).Values.State;
        var (date, isProcessing) = ((await game).Values.Date, (await game).Values.IsProcessing);

        return new ContinueState
        {
            Step = ContinueConstants.StepOf(state, isProcessing),
            Key = state,
            Date = date,
            Unread = (await unread).Values.Unread
        };
    }

    public async Task<bool> IsMatchOnScreenAsync(CancellationToken cancellationToken = default)
    {
        return (await bridge.GetJsonAsync<BridgeContinuePressDto>(ContinueConstants.MatchCheck, cancellationToken)).InMatch == true;
    }

    public Task PressAsync(CancellationToken cancellationToken = default)
    {
        return bridge.WriteAsync<BridgeContinuePressDto>(BridgeQuery.Write(ContinueConstants.PressEndpoint, []), cancellationToken);
    }
}
