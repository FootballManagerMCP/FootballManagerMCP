using FluentResults;
using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Application.ResultErrors;
using FootballManager.Domain.Staff;

namespace FootballManager.Application.Services;

public class StaffSearchService(IStaffSearchGameClient client)
{
    private const int GameLimit = 10000;
    private const int PageSize = 100;

    public async Task<Result<StaffSearchResult>> RunAsync(
        StaffSearchCriteria criteria, bool apply, CancellationToken cancellationToken = default) =>
        await ExecuteAsync(criteria, apply, false, cancellationToken);

    public async Task<Result<StaffSearchResult>> ResultsAsync(
        StaffSearchCriteria criteria, CancellationToken cancellationToken = default) =>
        await ExecuteAsync(criteria, false, true, cancellationToken);

    private async Task<Result<StaffSearchResult>> ExecuteAsync(
        StaffSearchCriteria criteria, bool apply, bool readOnly, CancellationToken cancellationToken)
    {
        try
        {
            var current = await client.ReadSearchAsync(cancellationToken);
            var before = current.Filters;
            var planned = new StaffSearchFilters(
                Parse(criteria.Role, before.Role), Parse(criteria.Employment, before.Employment),
                new StaffInterest(criteria.FirstTeam ?? before.Interest.FirstTeam,
                    criteria.Reserves ?? before.Interest.Reserves, criteria.YouthTeam ?? before.Interest.YouthTeam));

            if (readOnly && before != planned)
            {
                throw new ArgumentException("Use run_staff_search to change FM filters.");
            }

            var result = new StaffSearchResult
            {
                Before = before, Planned = planned, Applied = apply,
                Offset = criteria.Offset, Limit = criteria.Limit, Descending = criteria.Descending
            };

            if (criteria.Offset < 0 || criteria.Limit is < 1 or > PageSize)
            {
                throw new ArgumentException("Use a non-negative offset and a limit from 1 to 100.");
            }

            foreach (var (name, value) in criteria.MinimumAttributes ?? [])
            {
                var key = Parse<StaffSearchAttribute>(name, default).ToString();
                if (value is < 1 or > 20 || !result.MinimumAttributes.TryAdd(key, value))
                {
                    throw new ArgumentException($"Specify {key} once with a minimum from 1 to 20.");
                }
            }

            if (criteria.SortBy is { } sort)
            {
                result.SortBy = new[] { "Name", "Age", "Wage" }.FirstOrDefault(
                    key => key.Equals(sort, StringComparison.OrdinalIgnoreCase))
                    ?? Parse<StaffSearchAttribute>(sort, default).ToString();
            }

            var state = apply ? await client.ApplyAsync(planned, cancellationToken) : current;
            result.PeopleFound = state.PeopleFound;
            result.Available = Math.Min(GameLimit, result.PeopleFound);
            if (apply || readOnly)
            {
                await PopulateAsync(result, state, cancellationToken);
            }

            return result;
        }
        catch (ArgumentException exception)
        {
            return Result.Fail<StaffSearchResult>(new ValidationError("search", [exception.Message]));
        }
        catch (GameRejectedException exception)
        {
            return Result.Fail<StaffSearchResult>(new ValidationError("game", [exception.Message]));
        }
        catch (GameUnavailableException exception)
        {
            return Result.Fail<StaffSearchResult>(new GameUnavailableError(exception.Message));
        }
    }

    private static T Parse<T>(string? key, T fallback) where T : struct, Enum
    {
        if (key is null)
        {
            return fallback;
        }

        if (Enum.TryParse<T>(key, true, out var value) && value.ToString().Equals(key, StringComparison.OrdinalIgnoreCase)
            && Enum.IsDefined(value))
        {
            return value;
        }

        throw new ArgumentException($"Unknown {typeof(T).Name} '{key}'. Use {string.Join(", ", Enum.GetNames<T>())}.");
    }

    private async Task PopulateAsync(StaffSearchResult result, StaffSearchState state, CancellationToken token)
    {
        // With no local criteria a page can be read directly. Otherwise filter and order across all accessible
        // rows before slicing, so a good match on FM's last page can still come first.
        if (result.MinimumAttributes.Count == 0 && result.SortBy is null)
        {
            result.Matching = result.Available;
            var take = Math.Min(result.Limit, result.Available - result.Offset);
            result.Candidates = take <= 0 ? [] : await client.ReadPageAsync(result.Offset, take, result.Available, token);
            return;
        }

        var seen = new HashSet<long>();
        var matches = new List<StaffCandidate>();
        for (var skip = 0; skip < result.Available; skip += PageSize)
        {
            var count = Math.Min(PageSize, result.Available - skip);
            var page = await client.ReadPageAsync(skip, count, result.Available, token);
            foreach (var candidate in page)
            {
                if (!seen.Add(candidate.Id))
                {
                    throw new GameUnavailableException("Staff search order changed during the scan. Retry the search.");
                }

                if (result.MinimumAttributes.All(pair => candidate.Attributes.GetValueOrDefault(pair.Key) >= pair.Value))
                {
                    matches.Add(candidate);
                }
            }
        }

        if (await client.ReadSearchAsync(token) != state)
        {
            throw new GameUnavailableException("The staff search changed during the scan. Retry the search.");
        }

        result.Matching = matches.Count;
        result.Candidates = Ordered(matches, result.SortBy, result.Descending)
            .Skip(result.Offset).Take(result.Limit).ToList();
    }

    private static IEnumerable<StaffCandidate> Ordered(List<StaffCandidate> rows, string? sort, bool descending)
    {
        if (sort is null)
        {
            return rows;
        }

        if (sort == "Name")
        {
            return (descending ? rows.OrderByDescending(row => row.Name) : rows.OrderBy(row => row.Name))
                .ThenBy(row => row.Id);
        }

        long? Value(StaffCandidate row) => sort switch
        {
            "Age" => row.Age,
            "Wage" => row.WeeklyWageGbp,
            _ => row.Attributes.TryGetValue(sort, out var rating) ? rating : null
        };

        var knownFirst = rows.OrderBy(row => Value(row) is null);
        return (descending ? knownFirst.ThenByDescending(Value) : knownFirst.ThenBy(Value)).ThenBy(row => row.Id);
    }
}
