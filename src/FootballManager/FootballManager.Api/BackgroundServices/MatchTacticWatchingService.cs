using FootballManager.Api.Extensions;
using FootballManager.Application.Exceptions;
using FootballManager.Application.Services;

namespace FootballManager.Api.BackgroundServices;

/// <summary>
/// Looks at the user's match every few seconds while it's being played, so the changes made to its tactic are kept with
/// the match clock: the game keeps no record of them. Each look takes its turn with the API's requests.
/// </summary>
public sealed class MatchTacticWatchingService(IMatchTacticWatcher watcher, ILogger<MatchTacticWatchingService> logger)
    : BackgroundService
{
    // A match runs through many game minutes a real minute: a look every few seconds places a change within a minute or
    // so of the match clock. Between matches a look only asks whether one has started.
    private static readonly TimeSpan DuringMatch = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan NoMatch = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan NoGame = TimeSpan.FromSeconds(60);

    // A look holds the game's turn: one the game is too busy to answer gives it up rather than hold the requests up.
    private static readonly TimeSpan LookTimeout = TimeSpan.FromSeconds(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var wait = await LookAsync(stoppingToken);
            await Task.Delay(wait, stoppingToken);
        }
    }

    private async Task<TimeSpan> LookAsync(CancellationToken stoppingToken)
    {
        await OneGameRequestAtATime.Gate.WaitAsync(stoppingToken);

        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
            timeout.CancelAfter(LookTimeout);

            return await watcher.LookAsync(timeout.Token) ? DuringMatch : NoMatch;
        }
        catch (GameUnavailableException exception)
        {
            logger.LogDebug("No look at the match: {Reason}", exception.Message);
            return NoGame;
        }
        catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
        {
            logger.LogWarning("A look at the match took longer than {Timeout}", LookTimeout);
            return NoMatch;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "A look at the match failed");
            return NoMatch;
        }
        finally
        {
            OneGameRequestAtATime.Gate.Release();
        }
    }
}
