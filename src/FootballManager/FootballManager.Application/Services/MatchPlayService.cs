using FluentResults;
using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Application.ResultErrors;
using FootballManager.Domain.Matches;
using FootballManager.Domain.Matches.Playing;

namespace FootballManager.Application.Services;

public interface IMatchPlayService
{
    /// <summary>
    /// Plays the user's match up to its next check and holds it there, only when <paramref name="apply"/> is set:
    /// confirms the team and kicks off when it hasn't started, and leaves the match once it's over. The check is
    /// <paramref name="untilMinute"/>, else the next regular one, or whatever stops the match first. Not found when
    /// there's no match to play.
    /// </summary>
    Task<Result<PlayedMatch>> PlayAsync(int? untilMinute, bool apply, CancellationToken cancellationToken = default);
}

// The match never runs on after a call: it's paused at the check, and also when the call is given up or fails halfway.
public class MatchPlayService(
    IMatchPlayGameClient game, IContinueGameClient continueButton, IMatchesService matches, MatchPacing? pacing = null) : IMatchPlayService
{
    private const string UntilMinute = "untilMinute";

    // Enough for every step from the team talk to kick-off, or from the final whistle out of the match.
    private const int MaxPresses = 10;

    // The match stops for a moment by itself now and then: it's interrupted once it has stayed so for a few looks.
    private const int SettledLooks = 4;

    private static readonly MatchStage[] HeldStages = [MatchStage.TeamSelection, MatchStage.Loading, MatchStage.Break, MatchStage.FullTime];

    private readonly MatchPacing _pacing = pacing ?? new MatchPacing();

    public async Task<Result<PlayedMatch>> PlayAsync(int? untilMinute, bool apply, CancellationToken cancellationToken = default)
    {
        try
        {
            var standing = await game.GetStandingAsync(cancellationToken);

            if (standing.Stage == MatchStage.None)
            {
                return Result.Fail<PlayedMatch>(new EntityDoesNotExistError());
            }

            if (untilMinute <= (MatchClock.Minutes(standing.Clock) ?? 0))
            {
                return Result.Fail<PlayedMatch>(new ValidationError(
                    UntilMinute, [$"The match is already at {standing.Clock ?? "00:00"}: give a later minute, or none for the next check."]));
            }

            var played = new PlayedMatch { Save = await continueButton.GetSaveAsync(cancellationToken), Standing = standing };

            if (apply && standing.Stage != MatchStage.GameScreen)
            {
                (played.Standing, played.StoppedBy) = await PlayOnAsync(standing, untilMinute, cancellationToken);
                played.Applied = true;
            }

            if (played.Standing.IsOnScreen)
            {
                var match = await matches.GetLiveMatchAsync(cancellationToken);
                played.Match = match.IsSuccess ? match.Value : null;
            }

            return Result.Ok(played);
        }
        catch (GameUnavailableException exception)
        {
            return Result.Fail<PlayedMatch>(new GameUnavailableError(exception.Message));
        }
        catch (GameRejectedException exception)
        {
            return Result.Fail<PlayedMatch>(new ValidationError("game", [exception.Message]));
        }
    }

    private async Task<(MatchStanding, MatchStop)> PlayOnAsync(MatchStanding standing, int? untilMinute, CancellationToken cancellationToken)
    {
        var deadline = DateTime.UtcNow + _pacing.Call;
        var wasOnScreen = standing.IsOnScreen;

        try
        {
            standing = await GoOnAsync(standing, deadline, cancellationToken);

            if (standing.Stage is MatchStage.Playing or MatchStage.Paused)
            {
                return await WatchAsync(standing, untilMinute, deadline, cancellationToken);
            }

            return (standing, standing.Stage switch
            {
                MatchStage.GameScreen => MatchStop.GameScreen,
                _ when wasOnScreen && !standing.IsOnScreen => MatchStop.LeftMatch,
                _ => MatchStop.TimeLimit
            });
        }
        catch (Exception)
        {
            await HoldAsync();
            throw;
        }
    }

    // From where the game waits for the user to where the match is played, or left when it's over: confirms the team,
    // then presses Continue past the team talk and the walk out, or past the end of the match.
    private async Task<MatchStanding> GoOnAsync(MatchStanding standing, DateTime deadline, CancellationToken cancellationToken)
    {
        var leaving = standing.Stage == MatchStage.FullTime;
        var presses = 0;

        while (HeldStages.Contains(standing.Stage) && !(leaving && !standing.IsOnScreen) && DateTime.UtcNow < deadline)
        {
            if (standing.Stage == MatchStage.Loading)
            {
                standing = await LookAsync(standing, cancellationToken);
                continue;
            }

            if (presses++ == MaxPresses)
            {
                throw new GameRejectedException($"The game stays at {standing.Key}: go on from there in the game.");
            }

            var before = standing;

            // The game asks for a yes to the team once Continue has been pressed on the team's screen; pressing it again
            // only asks again.
            if (before.Key == MatchKeys.SubmitTeam)
            {
                await game.ConfirmTeamAsync(cancellationToken);
                standing = await EnterAsync(before, cancellationToken);
                continue;
            }

            await continueButton.PressAsync(cancellationToken);
            standing = await WaitAsync(before, now => now.Key != before.Key || now.Stage != before.Stage, _pacing.Reaction, cancellationToken);
        }

        return standing;
    }

    private async Task<MatchStanding> EnterAsync(MatchStanding before, CancellationToken cancellationToken)
    {
        var standing = await WaitAsync(before, now => now.Key != before.Key || now.IsOnScreen, _pacing.Reaction, cancellationToken);

        if (standing.Key == before.Key && !standing.IsOnScreen)
        {
            throw new GameRejectedException(
                "The game doesn't take the team as it is: a place on the pitch or the bench is probably empty, or held by a player " +
                "who can't play. Put it right with set_tactic, then play the match again.");
        }

        return await WaitAsync(standing, now => now.IsOnScreen && now.Stage != MatchStage.Loading, _pacing.Loading, cancellationToken);
    }

    private async Task<(MatchStanding, MatchStop)> WatchAsync(
        MatchStanding start, int? untilMinute, DateTime deadline, CancellationToken cancellationToken)
    {
        var check = untilMinute ?? MatchChecks.NextAfter(MatchClock.Minutes(start.Clock) ?? 0, start.Period);
        var paused = 0;

        // The game goes on by itself once the screen is closed: playing it before it has would pause it again.
        if (start.IsHeldForInjury)
        {
            await game.CloseTacticsScreenAsync(cancellationToken);
            await WaitAsync(start, now => now.Stage != MatchStage.Paused, _pacing.Reaction, cancellationToken);
        }

        await game.SetPlayingAsync(true, cancellationToken);

        while (true)
        {
            var standing = await LookAsync(start, cancellationToken);
            paused = standing.Stage == MatchStage.Paused ? paused + 1 : 0;

            // A read left unanswered isn't a change.
            standing = standing with
            {
                GoalsFor = standing.GoalsFor ?? start.GoalsFor,
                GoalsAgainst = standing.GoalsAgainst ?? start.GoalsAgainst,
                RedCards = standing.RedCards ?? start.RedCards,
                InjuredPlayers = standing.InjuredPlayers ?? start.InjuredPlayers
            };

            if (StopAt(start, standing, check, paused, deadline) is not { } stop)
            {
                // What couldn't be read before kick-off is the first answer after it.
                start = start with
                {
                    RedCards = start.RedCards ?? standing.RedCards,
                    InjuredPlayers = start.InjuredPlayers ?? standing.InjuredPlayers
                };
                continue;
            }

            if (standing.Stage == MatchStage.Playing)
            {
                standing = await PauseAsync(standing, cancellationToken);
            }

            return (standing, stop);
        }
    }

    private static MatchStop? StopAt(MatchStanding start, MatchStanding now, int? check, int paused, DateTime deadline)
    {
        if (now.Stage == MatchStage.FullTime)
        {
            return MatchStop.FullTime;
        }

        if (now.Stage == MatchStage.Break)
        {
            return MatchStop.Break;
        }

        if (now.Stage == MatchStage.None || !now.IsOnScreen)
        {
            return MatchStop.LeftMatch;
        }

        if (now.GoalsFor != start.GoalsFor || now.GoalsAgainst != start.GoalsAgainst)
        {
            return MatchStop.ScoreChanged;
        }

        if (now.RedCards > start.RedCards)
        {
            return MatchStop.RedCard;
        }

        if (now.InjuredPlayers > start.InjuredPlayers)
        {
            return MatchStop.PlayerInjured;
        }

        if (now.Stage == MatchStage.GameScreen)
        {
            return MatchStop.GameScreen;
        }

        if (MatchClock.Minutes(now.Clock) >= check)
        {
            return MatchStop.Minute;
        }

        if (paused >= SettledLooks)
        {
            return now.IsHeldForInjury ? MatchStop.PlayerInjured : MatchStop.Interrupted;
        }

        return DateTime.UtcNow >= deadline ? MatchStop.TimeLimit : null;
    }

    private async Task<MatchStanding> PauseAsync(MatchStanding standing, CancellationToken cancellationToken)
    {
        if (await game.SetPlayingAsync(false, cancellationToken))
        {
            // The period may have ended in between, which stops the match just as well.
            var now = await game.GetStandingAsync(cancellationToken);

            return now.Stage != MatchStage.Playing
                ? now
                : throw new GameRejectedException($"The match didn't pause at {now.Clock}: it's still being played.");
        }

        return await game.GetStandingAsync(cancellationToken) is { IsOnScreen: true } paused ? paused : standing;
    }

    // The call is over, whatever ended it: the match mustn't be played on unwatched. Nothing more can be done when the
    // game doesn't take this either, or has no match on.
    private async Task HoldAsync()
    {
        try
        {
            await game.SetPlayingAsync(false, CancellationToken.None);
        }
        catch (Exception exception) when (exception is GameUnavailableException or GameRejectedException)
        {
        }
    }

    // Looks until the standing is as wanted, or the time is up; the last one seen either way.
    private async Task<MatchStanding> WaitAsync(
        MatchStanding standing, Func<MatchStanding, bool> wanted, TimeSpan time, CancellationToken cancellationToken)
    {
        var deadline = DateTime.UtcNow + time;

        do
        {
            standing = await LookAsync(standing, cancellationToken);
        }
        while (!wanted(standing) && DateTime.UtcNow < deadline);

        return standing;
    }

    // A game too busy to answer (loading the match, say) stands where it stood.
    private async Task<MatchStanding> LookAsync(MatchStanding last, CancellationToken cancellationToken)
    {
        await Task.Delay(_pacing.Poll, cancellationToken);

        try
        {
            return await game.GetStandingAsync(cancellationToken);
        }
        catch (GameUnavailableException)
        {
            return last;
        }
    }
}
