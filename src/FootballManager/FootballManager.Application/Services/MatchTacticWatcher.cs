using System.Globalization;
using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Domain.Matches;
using Microsoft.Extensions.DependencyInjection;

namespace FootballManager.Application.Services;

/// <summary>
/// Watches the tactic of the user's match while it's being played. The game copies the active slot at kick-off and
/// keeps only that copy as it stands, so the changes made during the match are only known by looking again and again.
/// </summary>
public interface IMatchTacticWatcher
{
    /// <summary>The log of the match being played, null when none is.</summary>
    MatchTacticLog? Current { get; }

    /// <summary>
    /// Looks at the user's match once, recording the changes made to its tactic since the last look, and saves the log.
    /// Returns false when no match is being played.
    /// </summary>
    Task<bool> LookAsync(CancellationToken cancellationToken = default);
}

public sealed class MatchTacticWatcher(IServiceScopeFactory scopes, ITacticLogStore store) : IMatchTacticWatcher, IDisposable
{
    private readonly SemaphoreSlim _turn = new(1, 1);

    // Kept for the match: the game's names for what a tactic holds are read once, so every look names it the same way.
    private IServiceScope? _scope;
    private MatchTacticLog? _log;

    public MatchTacticLog? Current => _log;

    public async Task<bool> LookAsync(CancellationToken cancellationToken = default)
    {
        await _turn.WaitAsync(cancellationToken);

        try
        {
            _scope ??= scopes.CreateScope();
            var game = _scope.ServiceProvider.GetRequiredService<ILiveMatchGameClient>();
            var look = await game.GetLiveTacticAsync(cancellationToken);

            if (look is null)
            {
                _log = null;
                EndScope();
                return false;
            }

            if (!DateOnly.TryParseExact(look.Date, MatchesService.DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                return true;
            }

            if (_log is null || _log.Date != date || _log.TeamId != look.TeamId)
            {
                // A log saved before the API restarted carries on from where it was.
                _log = await store.FindAsync(look.TeamId, date, cancellationToken) ?? MatchTacticLog.Begin(date, look);
            }

            var changes = _log.Record(look);

            // The numbers so far where spells can start: at the first look and whenever something changed.
            if (_log.Marks.Count == 0 || changes.Count > 0)
            {
                _log.Mark(look.Clock, look.Period, await NumbersAsync(game, cancellationToken), changes.Count);
            }

            await store.SaveAsync(_log, cancellationToken);
            return true;
        }
        catch
        {
            // The next look reads the game's names again; the log carries on.
            EndScope();
            throw;
        }
        finally
        {
            _turn.Release();
        }
    }

    // Numbers the game doesn't give leave the spells around them without, rather than lose the changes.
    private static async Task<MatchNumbers?> NumbersAsync(ILiveMatchGameClient game, CancellationToken cancellationToken)
    {
        try
        {
            return await game.GetLiveNumbersAsync(cancellationToken);
        }
        catch (GameUnavailableException) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    public void Dispose()
    {
        EndScope();
        _turn.Dispose();
    }

    private void EndScope()
    {
        _scope?.Dispose();
        _scope = null;
    }
}
