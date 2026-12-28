using FootballManager.Application.ResultErrors;
using FootballManager.Application.Services;
using FootballManager.Domain.Continuing;

namespace FootballManager.Tests;

// Time can't be turned back in the game: a step never goes further than it says.
public class ContinueServiceTests
{
    private static readonly ContinuePacing Quick = new()
    {
        Poll = TimeSpan.FromMilliseconds(1),
        Reaction = TimeSpan.FromMilliseconds(200),
        Processing = TimeSpan.FromSeconds(5)
    };

    [Fact]
    public async Task A_dry_run_says_where_the_game_stands_and_presses_nothing()
    {
        var game = new ContinuingGame().Holds(1).Holds(2);

        var step = await StepAsync(game, apply: false);

        Assert.Equal((false, ContinueStep.OpenMessages, 2), (step.Applied, step.Next, step.Unread));
        Assert.Equal(("A save", "2026-07-13"), (step.Save, step.Date));
        Assert.Empty(step.Messages);
        Assert.Equal(0, game.Presses);
    }

    [Fact]
    public async Task Unread_messages_are_opened_first_and_time_waits()
    {
        var game = new ContinuingGame().Holds(1, isRead: true).Holds(2).Holds(3);

        var step = await StepAsync(game);

        Assert.Equal([3, 2], step.Messages.Select(message => message.Id));
        Assert.All(step.Messages, message => Assert.True(message.IsRead));
        Assert.Equal((true, ContinueStep.Advance, 0), (step.Applied, step.Next, game.DaysPlayed));
        Assert.Equal(2, game.Presses);
    }

    [Fact]
    public async Task With_nothing_unread_the_game_moves_on_and_brings_back_what_arrived()
    {
        var game = new ContinuingGame().Holds(1, isRead: true).Brings(2).Brings(3);

        var step = await StepAsync(game);

        Assert.Equal(("2026-07-13", "2026-07-14"), (step.From, step.Date));
        Assert.Equal([3, 2], step.Messages.Select(message => message.Id));
        Assert.Equal((ContinueStep.Advance, 1), (step.Next, game.DaysPlayed));
    }

    // The button points to whichever message it wants answered, which needn't be among the newest.
    [Fact]
    public async Task A_message_waiting_for_an_answer_stops_the_game()
    {
        var game = new ContinuingGame().Holds(1, isRead: true, mustReply: true);
        Enumerable.Range(2, 40).ToList().ForEach(id => game.Holds(id, isRead: true));

        var step = await StepAsync(game);

        Assert.Equal((false, ContinueStep.AnswerMessage), (step.Applied, step.Next));
        Assert.Equal(1, Assert.Single(step.MustAnswer).Id);
        Assert.Equal(0, game.Presses);
    }

    [Fact]
    public async Task The_other_messages_are_opened_before_stopping_at_one_to_answer()
    {
        var game = new ContinuingGame().Brings(1).Brings(2, mustReply: true).Brings(3);

        var step = await StepAsync(game);

        Assert.Equal([3, 1], step.Messages.Select(message => message.Id));
        Assert.Equal(2, Assert.Single(step.MustAnswer).Id);
        Assert.Equal((ContinueStep.AnswerMessage, 1), (step.Next, step.Unread));
    }

    [Theory]
    [InlineData("Match", false)]
    [InlineData("CanContinue", true)]
    public async Task A_match_is_never_started_nor_played(string state, bool onScreen)
    {
        var game = new ContinuingGame { Screen = onScreen ? null : state, MatchOnScreen = onScreen };

        var step = await StepAsync(game);

        Assert.Equal((false, ContinueStep.GameScreen, state), (step.Applied, step.Next, step.State));
        Assert.Equal(0, game.Presses);
    }

    [Fact]
    public async Task A_game_too_busy_to_answer_is_still_processing()
    {
        var game = new ContinuingGame { AnswersWhileProcessing = false, ProcessingLooks = 6 }.Brings(1);

        var step = await StepAsync(game);

        Assert.Equal((ContinueStep.Advance, "2026-07-14"), (step.Next, step.Date));
        Assert.Single(step.Messages);
    }

    [Fact]
    public async Task A_day_longer_than_the_call_is_picked_up_by_the_next_one()
    {
        var game = new ContinuingGame { ProcessingLooks = 40 }.Brings(1);

        var impatient = Quick with { Reaction = TimeSpan.Zero, Processing = TimeSpan.FromMilliseconds(20) };

        var first = (await Service(game, impatient).ContinueAsync(apply: true)).Value;
        var second = await StepAsync(game);

        Assert.Equal((true, ContinueStep.Wait), (first.Applied, first.Next));
        Assert.Equal((ContinueStep.Advance, 1), (second.Next, second.Messages.Count));
        Assert.Equal(1, game.DaysPlayed);
    }

    [Fact]
    public async Task An_inbox_that_doesnt_answer_doesnt_hide_that_the_game_moved_on()
    {
        var game = new ContinuingGame { InboxFailsAfterDay = true }.Brings(1, mustReply: true);

        var step = await StepAsync(game);

        Assert.Equal((true, "2026-07-14", ContinueStep.AnswerMessage), (step.Applied, step.Date, step.Next));
        Assert.Empty(step.MustAnswer);
    }

    // The game once listed a bid before it had its contents: opened blank, nobody would have heard of it.
    [Fact]
    public async Task Messages_that_cant_be_read_yet_stay_unread()
    {
        var game = new ContinuingGame { InboxFailsAfterDay = true }.Brings(1);

        var step = await StepAsync(game);

        Assert.Equal((true, "2026-07-14", ContinueStep.OpenMessages, 1), (step.Applied, step.Date, step.Next, step.Unread));
        Assert.Empty(step.Messages);
        Assert.Equal(1, game.Presses);
    }

    private static ContinueService Service(ContinuingGame game, ContinuePacing pacing)
    {
        return new ContinueService(game, game, pacing);
    }

    private static async Task<ContinuedGame> StepAsync(ContinuingGame game, bool apply = true)
    {
        var result = await Service(game, Quick).ContinueAsync(apply);

        Assert.False(result.HasError<GameUnavailableError>());
        return result.Value;
    }
}
