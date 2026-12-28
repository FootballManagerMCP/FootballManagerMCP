using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Domain.Continuing;
using FootballManager.Domain.Messages;

namespace FootballManager.Tests;

/// <summary>
/// A game whose Continue button works as the real one does: it opens the unread messages one by one, stops at one
/// waiting for an answer, and otherwise processes for a few looks, after which the next day's messages are in.
/// </summary>
public sealed class ContinuingGame : IContinueGameClient, IInboxGameClient
{
    private readonly List<InboxMessage> _inbox = [];
    private readonly List<InboxMessage> _arriving = [];
    private DateOnly _date = new(2026, 7, 13);
    private int _processing;
    private int _lag;

    /// <summary>The game's screen the button leads to once nothing else is waiting.</summary>
    public string? Screen { get; init; }

    public bool MatchOnScreen { get; init; }

    /// <summary>How many looks a day takes to process, and whether the game answers during them.</summary>
    public int ProcessingLooks { get; init; } = 3;
    public bool AnswersWhileProcessing { get; init; } = true;

    /// <summary>The inbox stops answering once the day has moved on.</summary>
    public bool InboxFailsAfterDay { get; init; }

    public int Presses { get; private set; }
    public int DaysPlayed { get; private set; }

    public ContinuingGame Holds(int id, bool isRead = false, bool mustReply = false)
    {
        _inbox.Insert(0, Message(id, isRead, mustReply));
        return this;
    }

    public ContinuingGame Brings(int id, bool mustReply = false)
    {
        _arriving.Insert(0, Message(id, isRead: false, mustReply));
        return this;
    }

    public ContinuingGame StartsProcessing()
    {
        _processing = ProcessingLooks;
        return this;
    }

    public Task<string?> GetSaveAsync(CancellationToken cancellationToken = default) => Task.FromResult<string?>("A save");

    public Task<bool> IsMatchOnScreenAsync(CancellationToken cancellationToken = default) => Task.FromResult(MatchOnScreen);

    public Task<ContinueState> GetStateAsync(CancellationToken cancellationToken = default)
    {
        if (_processing > 0)
        {
            if (--_processing == 0)
            {
                _date = _date.AddDays(1);
                DaysPlayed++;
                _inbox.InsertRange(0, _arriving);
                _arriving.Clear();
            }
            else if (!AnswersWhileProcessing)
            {
                throw new GameUnavailableException("The game didn't answer in time.");
            }

            return Task.FromResult(State(ContinueStep.Wait, "Processing"));
        }

        // The button turns a look after the last message is read.
        if (_lag > 0)
        {
            _lag--;
            return Task.FromResult(State(ContinueStep.OpenMessages, "Messages"));
        }

        return Task.FromResult(Next());
    }

    public Task PressAsync(CancellationToken cancellationToken = default)
    {
        Presses++;

        switch (Next().Step)
        {
            case ContinueStep.OpenMessages:
                Openable().First().IsRead = true;
                _lag = Openable().Any() ? 0 : 2;
                break;
            case ContinueStep.Advance:
                _processing = ProcessingLooks;
                break;
        }

        return Task.CompletedTask;
    }

    public Task<Inbox> GetInboxAsync(
        bool unreadOnly, int skip, int take, bool includeArticles, CancellationToken cancellationToken = default)
    {
        if (InboxFailsAfterDay && DaysPlayed > 0)
        {
            throw new GameUnavailableException("The game didn't answer in time.");
        }

        // Copies, as each read of the game gives new ones.
        var messages = _inbox.Where(message => !unreadOnly || !message.IsRead).Skip(skip).Take(take)
            .Select(message => Message(message.Id, message.IsRead, message.MustReply)).ToList();
        return Task.FromResult(new Inbox { Total = _inbox.Count, Messages = messages });
    }

    public Task<MessageAnswers?> GetAnswersAsync(int messageId, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public Task SendAnswerAsync(int messageId, int answerNumber, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    private ContinueState Next()
    {
        return Openable().Any() ? State(ContinueStep.OpenMessages, "Messages")
            : _inbox.Any(message => message.MustReply) ? State(ContinueStep.AnswerMessage, "NeedAction")
            : Screen is not null ? State(ContinueStep.GameScreen, Screen)
            : State(ContinueStep.Advance, "CanContinue");
    }

    private IEnumerable<InboxMessage> Openable()
    {
        return _inbox.Where(message => message is { IsRead: false, MustReply: false });
    }

    private ContinueState State(ContinueStep step, string key)
    {
        return new ContinueState
        {
            Step = step,
            Key = key,
            Date = _date.ToString("yyyy-MM-dd"),
            Unread = _inbox.Count(message => !message.IsRead)
        };
    }

    private static InboxMessage Message(int id, bool isRead, bool mustReply)
    {
        return new InboxMessage { Id = id, Title = $"Message {id}", IsRead = isRead, MustReply = mustReply };
    }
}
