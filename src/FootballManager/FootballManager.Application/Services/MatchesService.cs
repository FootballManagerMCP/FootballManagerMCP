using System.Globalization;
using FluentResults;
using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Application.ResultErrors;
using FootballManager.Domain.Matches;

namespace FootballManager.Application.Services;

public interface IMatchesService
{
    Task<Result<SeasonMatches>> GetMatchesAsync(bool includeFriendlies = false, CancellationToken cancellationToken = default);

    Task<Result<MatchDetail>> GetMatchAsync(string date, CancellationToken cancellationToken = default);

    /// <summary>A match's Data Hub charts, or one player's heat map; not found when the game has no such match or map.</summary>
    Task<Result<MatchCharts>> GetMatchChartsAsync(string date, int? playerId = null, CancellationToken cancellationToken = default);

    /// <summary>The user's match being played, as it stands; not found when none is.</summary>
    Task<Result<LiveMatch>> GetLiveMatchAsync(CancellationToken cancellationToken = default);
}

public class MatchesService(
    IMatchesGameClient gameClient, ILiveMatchGameClient liveClient, IMatchTacticWatcher tacticWatcher,
    ITacticLogStore tacticLogs) : IMatchesService
{
    public const string DateFormat = "yyyy-MM-dd";

    public async Task<Result<LiveMatch>> GetLiveMatchAsync(CancellationToken cancellationToken = default)
    {
        await LookAtTacticAsync(cancellationToken);

        LiveMatch? match;

        try
        {
            match = await liveClient.GetLiveMatchAsync(cancellationToken);
        }
        catch (GameUnavailableException exception)
        {
            return Result.Fail<LiveMatch>(new GameUnavailableError(exception.Message));
        }

        if (match is null)
        {
            return Result.Fail<LiveMatch>(new EntityDoesNotExistError());
        }

        if (tacticWatcher.Current is { } log && Format(log.Date) == match.Date)
        {
            match.Tactic = log.Current;
            match.TacticalChanges = [.. log.Changes];
            match.TacticWatchedFrom = log.WatchedFrom;
            match.Spells = MatchSpells.Of(log, Now(match), ongoing: true);
        }

        return Result.Ok(match);
    }

    private static MatchMark Now(LiveMatch match)
    {
        return new MatchMark
        {
            Clock = match.Clock,
            Period = match.Period,
            Numbers = new MatchNumbers
            {
                GoalsFor = match.GoalsFor,
                GoalsAgainst = match.GoalsAgainst,
                For = match.TeamStats,
                Against = match.OpponentStats
            }
        };
    }

    // The match's own totals close the last spell when it was watched to the final whistle; a watch that stopped before
    // leaves that spell without numbers.
    private static MatchMark End(MatchTacticLog log, MatchDetail match)
    {
        return new MatchMark
        {
            Clock = log.WatchedUntil,
            Period = log.LastPeriod,
            Numbers = log.WatchedToTheEnd
                ? new MatchNumbers
                {
                    GoalsFor = match.Summary.Us.Goals,
                    GoalsAgainst = match.Summary.Them.Goals,
                    For = match.TeamStats,
                    Against = match.OpponentStats
                }
                : null
        };
    }

    // A look of its own, so the tactic is as it stands now and a change just made is logged. The match is read even when
    // its tactic can't be.
    private async Task LookAtTacticAsync(CancellationToken cancellationToken)
    {
        try
        {
            await tacticWatcher.LookAsync(cancellationToken);
        }
        catch (GameUnavailableException)
        {
        }
    }

    private static string Format(DateOnly date)
    {
        return date.ToString(DateFormat, CultureInfo.InvariantCulture);
    }

    public async Task<Result<SeasonMatches>> GetMatchesAsync(
        bool includeFriendlies = false, CancellationToken cancellationToken = default)
    {
        TeamFixtures fixtures;

        try
        {
            fixtures = await gameClient.GetFixturesAsync(cancellationToken);
        }
        catch (GameUnavailableException exception)
        {
            return Result.Fail<SeasonMatches>(new GameUnavailableError(exception.Message));
        }

        // Friendlies never count towards the record; they're only listed when asked for.
        var competitive = fixtures.Fixtures.Where(f => f.IsPlayed && !f.IsFriendly).ToList();

        return Result.Ok(new SeasonMatches
        {
            TeamName = fixtures.TeamName,
            Overall = MatchRecord.Of(competitive),
            Home = MatchRecord.Of(competitive.Where(f => f.Venue == Venue.Home)),
            Away = MatchRecord.Of(competitive.Where(f => f.Venue == Venue.Away)),
            Played = fixtures.Fixtures.Where(f => f.IsPlayed && (includeFriendlies || !f.IsFriendly)).ToList(),
            Upcoming = fixtures.Fixtures.Where(f => !f.IsPlayed).ToList()
        });
    }

    public async Task<Result<MatchCharts>> GetMatchChartsAsync(
        string date, int? playerId = null, CancellationToken cancellationToken = default)
    {
        if (!TryParse(date, out var day))
        {
            return Result.Fail<MatchCharts>(InvalidDate(nameof(date)));
        }

        MatchCharts? charts;

        try
        {
            charts = await gameClient.GetMatchChartsAsync(day, playerId, cancellationToken);
        }
        catch (GameUnavailableException exception)
        {
            return Result.Fail<MatchCharts>(new GameUnavailableError(exception.Message));
        }

        return charts is null || (playerId is not null && charts.HeatMap is null)
            ? Result.Fail<MatchCharts>(new EntityDoesNotExistError())
            : Result.Ok(charts);
    }

    private static bool TryParse(string date, out DateOnly day)
    {
        return DateOnly.TryParseExact(date, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out day);
    }

    private static ValidationError InvalidDate(string name)
    {
        return new ValidationError(name, [$"Use the match date as {DateFormat}, e.g. 2026-10-11."]);
    }

    public async Task<Result<MatchDetail>> GetMatchAsync(string date, CancellationToken cancellationToken = default)
    {
        if (!TryParse(date, out var day))
        {
            return Result.Fail<MatchDetail>(InvalidDate(nameof(date)));
        }

        MatchDetail? match;

        try
        {
            match = await gameClient.GetMatchAsync(day, cancellationToken);
        }
        catch (GameUnavailableException exception)
        {
            return Result.Fail<MatchDetail>(new GameUnavailableError(exception.Message));
        }

        if (match is null)
        {
            return Result.Fail<MatchDetail>(new EntityDoesNotExistError());
        }

        if (await tacticLogs.FindAsync(match.Summary.TeamId, day, cancellationToken) is { } log)
        {
            match.TacticalChanges = log.Changes;
            match.TacticWatchedFrom = log.WatchedFrom;
            match.TacticWatchedUntil = log.WatchedUntil;
            match.TacticAtStart = log.Start;
            match.Spells = MatchSpells.Of(log, End(log, match), ongoing: false);
        }

        return Result.Ok(match);
    }
}
