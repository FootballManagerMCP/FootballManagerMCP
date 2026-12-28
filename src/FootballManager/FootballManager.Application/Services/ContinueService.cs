using FluentResults;
using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Application.ResultErrors;
using FootballManager.Domain.Continuing;
using FootballManager.Domain.Messages;

namespace FootballManager.Application.Services;

public interface IContinueService
{
    /// <summary>
    /// Takes the game one step on, only when <paramref name="apply"/> is set: opens the unread messages when there are
    /// any, else moves on in time and opens those that arrive. Never goes past a message waiting for an answer, nor
    /// into a match or another of the game's screens.
    /// </summary>
    Task<Result<ContinuedGame>> ContinueAsync(bool apply, CancellationToken cancellationToken = default);
}

public class ContinueService(IContinueGameClient game, IInboxGameClient inbox, ContinuePacing? pacing = null) : IContinueService
{
    // The button changes a few times while the game processes: it's done once it has stayed the same for a few looks.
    private const int SettledLooks = 3;

    private readonly ContinuePacing _pacing = pacing ?? new ContinuePacing();

    public async Task<Result<ContinuedGame>> ContinueAsync(bool apply, CancellationToken cancellationToken = default)
    {
        try
        {
            var state = await game.GetStateAsync(cancellationToken);

            if (await game.IsMatchOnScreenAsync(cancellationToken))
            {
                state = state with { Step = ContinueStep.GameScreen };
            }

            var continued = new ContinuedGame { Save = await game.GetSaveAsync(cancellationToken), From = state.Date };

            if (apply)
            {
                state = await StepAsync(state, continued, cancellationToken);
            }

            continued.Date = state.Date;
            continued.Next = state.Step;
            continued.State = state.Key;
            continued.Unread = state.Unread;

            if (state.Step == ContinueStep.AnswerMessage)
            {
                continued.MustAnswer = await MustAnswerAsync(continued.Applied, cancellationToken);
            }

            return Result.Ok(continued);
        }
        catch (GameUnavailableException exception)
        {
            return Result.Fail<ContinuedGame>(new GameUnavailableError(exception.Message));
        }
        catch (GameRejectedException exception)
        {
            return Result.Fail<ContinuedGame>(new ValidationError("game", [exception.Message]));
        }
    }

    private async Task<ContinueState> StepAsync(ContinueState state, ContinuedGame continued, CancellationToken cancellationToken)
    {
        switch (state.Step)
        {
            // Messages nobody has seen yet: time waits until the next call.
            case ContinueStep.OpenMessages:
                return await OpenMessagesAsync(state, continued, cancellationToken);
            case ContinueStep.Advance:
                await game.PressAsync(cancellationToken);
                continued.Applied = true;
                await WaitAsync(state, now => now.Step != state.Step || now.Date != state.Date, cancellationToken);
                state = await SettleAsync(state, cancellationToken);
                break;
            // Pressed before, by the user or by a call that ran out of time.
            case ContinueStep.Wait:
                state = await SettleAsync(state, cancellationToken);
                break;
            default:
                return state;
        }

        return state.Step == ContinueStep.OpenMessages
            ? await OpenMessagesAsync(state, continued, cancellationToken)
            : state;
    }

    // A press opens one message, which marks it as read, until none is left or the button turns to something else (a
    // message waiting for an answer). They're read first, and never opened when they can't be: a message marked as read
    // that nobody saw could be a bid.
    private async Task<ContinueState> OpenMessagesAsync(ContinueState state, ContinuedGame continued, CancellationToken cancellationToken)
    {
        List<InboxMessage> unread;

        try
        {
            unread = await UnreadAsync(cancellationToken);
        }
        catch (GameUnavailableException) when (continued.Applied)
        {
            return state;
        }

        // No more presses than messages read: one that came in since waits for the next call.
        var pressesLeft = Math.Max(unread.Count, 1);

        while (state.Step == ContinueStep.OpenMessages)
        {
            // The last message is read a moment before the button turns: a press in between would move the game on.
            if (state.Unread is null or 0)
            {
                state = await WaitAsync(state, now => now.Step != ContinueStep.OpenMessages, cancellationToken);

                if (state.Step != ContinueStep.OpenMessages)
                {
                    break;
                }
            }

            if (pressesLeft-- == 0)
            {
                break;
            }

            var before = state;
            await game.PressAsync(cancellationToken);
            continued.Applied = true;
            state = await WaitAsync(before, now => now.Unread < before.Unread || now.Step != before.Step, cancellationToken);

            if (state == before)
            {
                break;
            }
        }

        if (state.Step == ContinueStep.Wait)
        {
            state = await SettleAsync(state, cancellationToken);
        }

        continued.Messages = await OpenedAsync(unread, cancellationToken);
        return state;
    }

    // Those no longer unread. When the game doesn't say, all of them: one told twice does no harm.
    private async Task<List<InboxMessage>> OpenedAsync(List<InboxMessage> unread, CancellationToken cancellationToken)
    {
        HashSet<int> left;

        try
        {
            left = (await UnreadAsync(cancellationToken)).Select(message => message.Id).ToHashSet();
        }
        catch (GameUnavailableException)
        {
            left = [];
        }

        var opened = unread.Where(message => !left.Contains(message.Id)).ToList();
        opened.ForEach(message => message.IsRead = true);
        return opened;
    }

    private async Task<List<InboxMessage>> UnreadAsync(CancellationToken cancellationToken)
    {
        return (await inbox.GetInboxAsync(unreadOnly: true, 0, InboxService.MaxLimit, false, cancellationToken)).Messages;
    }

    // Once the button is pressed there's no way back: a game too busy to list its messages mustn't hide that it moved on.
    private async Task<List<InboxMessage>> MustAnswerAsync(bool pressed, CancellationToken cancellationToken)
    {
        try
        {
            var messages = await inbox.GetInboxAsync(unreadOnly: false, 0, InboxService.MaxLimit, false, cancellationToken);
            return messages.Messages.Where(message => message.MustReply).ToList();
        }
        catch (GameUnavailableException) when (pressed)
        {
            return [];
        }
    }

    // Looks until the state is as wanted, or the time for the game to react is up; the last state seen either way.
    private async Task<ContinueState> WaitAsync(ContinueState state, Func<ContinueState, bool> wanted, CancellationToken cancellationToken)
    {
        var deadline = DateTime.UtcNow + _pacing.Reaction;

        do
        {
            await Task.Delay(_pacing.Poll, cancellationToken);
            state = await LookAsync(state, cancellationToken);
        }
        while (!wanted(state) && DateTime.UtcNow < deadline);

        return state;
    }

    // Waits for the game to stop processing. Still at it when the time is up, the state says so.
    private async Task<ContinueState> SettleAsync(ContinueState state, CancellationToken cancellationToken)
    {
        var deadline = DateTime.UtcNow + _pacing.Processing;
        var same = 0;

        while (same < SettledLooks && DateTime.UtcNow < deadline)
        {
            await Task.Delay(_pacing.Poll, cancellationToken);
            var now = await LookAsync(state, cancellationToken);
            same = now == state && now.Step != ContinueStep.Wait ? same + 1 : 0;
            state = now;
        }

        return state;
    }

    // A game too busy to answer is still processing.
    private async Task<ContinueState> LookAsync(ContinueState last, CancellationToken cancellationToken)
    {
        try
        {
            return await game.GetStateAsync(cancellationToken);
        }
        catch (GameUnavailableException)
        {
            return last with { Step = ContinueStep.Wait };
        }
    }
}
