using System.Globalization;
using System.Text.Json;
using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Domain.Players;
using FootballManager.Domain.Scouting;
using FootballManager.Infrastructure.Constants;
using FootballManager.Infrastructure.Dtos.Scouting;
using FootballManager.Infrastructure.Mappings;
using Mapster;

namespace FootballManager.Infrastructure.Clients;

// Reads the user's scouting through the MCPFM plugin: the scouting centre, the shortlist, the player search and the
// recruitment focuses with their players. Players are read with the user's manager and team as contexts, so the game
// answers with what the club's scouting knows of them, never more.
internal sealed class ScoutingBridgeClient(
    GameBridge bridge, GameVocabulary vocabulary, RemovedFocusLog removed, SearchPositions searchPositions) : IScoutingGameClient
{
    private const int SearchSteps = 10;
    private static readonly TimeSpan SearchStepPause = TimeSpan.FromMilliseconds(300);

    public async Task<ScoutingOverview> GetOverviewAsync(CancellationToken cancellationToken = default)
    {
        var counts = bridge.GetRecordAsync<BridgeScoutingCountsDto>(
            BridgeQuery.FromHuman()
                .WithHumanAndTeam()
                .Context(ScoutingConstants.PlayerRecruitment, true)
                .Props([
                    ScoutingConstants.CentreCounts, ScoutingConstants.ShortlistCount, ScoutingConstants.ScoutedPlayersCount,
                    ScoutingConstants.FocusListTypeFromHuman
                ]),
            cancellationToken);
        var scouts = bridge.GetListAsync<BridgeScoutDto>(
            BridgeQuery.FromHuman().List(ScoutingConstants.Scouts).WithHumanAndTeam().Props(ScoutingConstants.ScoutProperties),
            cancellationToken);
        var focuses = GetFocusesAsync(cancellationToken);
        var budget = GetBudgetAsync(cancellationToken);
        var shortlists = GetShortlistsAsync(cancellationToken);

        await Task.WhenAll(counts, scouts, focuses, budget, shortlists);

        var overview = (await counts).Values.Adapt<ScoutingOverview>();
        overview.Budget = await budget;
        overview.Scouts = (await scouts).Items.Select(scout => scout.Values.Adapt<Scout>()).ToList();
        overview.Focuses = await focuses;
        overview.Shortlists = await shortlists;
        return overview;
    }

    public async Task<List<Shortlist>> GetShortlistsAsync(CancellationToken cancellationToken = default)
    {
        var lists = await ShortlistStateAsync(cancellationToken);
        var selected = lists.Selected?.Index;

        return (lists.Shortlists ?? []).Select(list =>
        {
            var shortlist = list.Adapt<Shortlist>();
            shortlist.IsSelected = selected.HasValue && list.Index == selected;
            return shortlist;
        }).ToList();
    }

    public async Task SelectShortlistAsync(string name, CancellationToken cancellationToken = default)
    {
        var state = await ShortlistStateAsync(cancellationToken);
        await SelectShortlistAsync(FindShortlist(state, name), cancellationToken);
    }

    public async Task DeleteShortlistAsync(string name, CancellationToken cancellationToken = default)
    {
        var state = await ShortlistStateAsync(cancellationToken);
        var target = FindShortlist(state, name);

        if (target.IsDefault != false)
        {
            throw new GameRejectedException("The default shortlist can't be deleted.");
        }

        var previous = PreviousShortlist(state, target);

        try
        {
            if (previous is not null)
            {
                await SelectShortlistAsync(target, cancellationToken);
            }

            var ready = await ShortlistStateAsync(cancellationToken);
            if (ready.Selected?.DisplayString != name || ready.Selected?.IsDefault != false)
            {
                throw new GameRejectedException($"The game didn't select the shortlist '{name}' for deletion.");
            }

            await bridge.WriteAsync<JsonElement>(
                BridgeQuery.FromHuman().Base(ScoutingConstants.Manager)
                    .ToWrite("/native", ("event", ScoutingConstants.DeleteShortlistConfirmedEvent), ("data", "null"), ("template", "none")),
                cancellationToken);

            var after = await ShortlistStateAsync(cancellationToken);
            if (after.Shortlists?.Any(list => list.DisplayString == name) == true)
            {
                throw new GameRejectedException($"The game didn't delete the shortlist '{name}'.");
            }
        }
        finally
        {
            await RestoreShortlistAsync(previous);
        }
    }

    private static BridgeQuery OnShortlists() =>
        BridgeQuery.FromHuman().WithHumanAndTeam().Context(ScoutingConstants.PlayerRecruitment, true);

    private async Task<BridgeShortlistsDto> ShortlistStateAsync(CancellationToken cancellationToken)
    {
        var state = await bridge.GetRecordAsync<BridgeShortlistsDto>(
            OnShortlists().Props([ScoutingConstants.Shortlists, ScoutingConstants.SelectedShortlist]), cancellationToken);
        return state.Values;
    }

    private static BridgeShortlistDto FindShortlist(BridgeShortlistsDto state, string name)
    {
        var matches = (state.Shortlists ?? []).Where(list => list.DisplayString == name).ToList();
        if (matches.Count != 1 || !matches[0].Index.HasValue)
        {
            throw new GameRejectedException($"The game didn't identify a unique shortlist called '{name}'.");
        }

        return matches[0];
    }

    private static string? PreviousShortlist(BridgeShortlistsDto state, BridgeShortlistDto target)
    {
        if (state.Selected?.Index == target.Index)
        {
            return null;
        }

        var name = state.Selected?.DisplayString;
        if (name is null || FindShortlist(state, name).Index != state.Selected?.Index)
        {
            throw new GameRejectedException("The game didn't identify the current shortlist to restore it afterwards.");
        }

        return name;
    }

    private async Task RestoreShortlistAsync(string? name)
    {
        if (name is null)
        {
            return;
        }

        // Deleting a list renumbers the remaining entries. Resolve the saved name again instead of reusing its index.
        // Restore the UI even if the request was cancelled after the dropdown changed.
        var state = await ShortlistStateAsync(CancellationToken.None);
        await SelectShortlistAsync(FindShortlist(state, name), CancellationToken.None);
    }

    private async Task SelectShortlistAsync(BridgeShortlistDto target, CancellationToken cancellationToken)
    {
        var index = target.Index ?? throw new GameRejectedException("The shortlist has no dropdown index.");
        // The dropdown sets the selected record, then sends a separate event to rebuild its player table.
        await bridge.WriteAsync<JsonElement>(
            OnShortlists().ToWrite("/set", ("path", ScoutingConstants.SelectedShortlist),
                ("value", $"@{ScoutingConstants.Shortlists}[Index={index.ToString(CultureInfo.InvariantCulture)}]")),
            cancellationToken);
        await bridge.WriteAsync<JsonElement>(
            InSearch(BridgeQuery.FromHuman(), ScoutingConstants.ShortlistSearch)
                .Base(ScoutingConstants.PersonSearchRecord)
                .WithHumanAndTeam()
                .ToWrite("/native", ("event", ScoutingConstants.SelectShortlistEvent),
                    ("data", JsonSerializer.Serialize(new { Index = index })), ("template", "none")),
            cancellationToken);

        var after = await ShortlistStateAsync(cancellationToken);
        if (after.Selected?.Index != index || after.Selected.DisplayString != target.DisplayString)
        {
            throw new GameRejectedException($"The game didn't select the shortlist '{target.DisplayString}'.");
        }
    }

    public async Task<ScoutingBudget> GetBudgetAsync(CancellationToken cancellationToken = default)
    {
        var budget = await bridge.GetRecordAsync<BridgeScoutingBudgetDto>(
            BridgeQuery.FromHuman()
                .WithHumanAndTeam()
                .Props([ScoutingConstants.Budget, ScoutingConstants.CostsThisSeason, ScoutingConstants.CostsThisMonth]),
            cancellationToken);

        var result = budget.Values.Adapt<ScoutingBudget>();
        var displays = await bridge.FormatMoneyAsync(
            [result.Budget, result.SpentThisSeason, result.SpentThisMonth, result.Remaining], cancellationToken);
        result.BudgetDisplay = Display(result.Budget);
        result.SpentThisSeasonDisplay = Display(result.SpentThisSeason);
        result.SpentThisMonthDisplay = Display(result.SpentThisMonth);
        result.RemainingDisplay = Display(result.Remaining);

        return result;

        string? Display(long? amount) => amount is { } value ? displays.GetValueOrDefault(value) : null;
    }

    public async Task<List<RecruitmentFocus>> GetFocusesAsync(CancellationToken cancellationToken = default)
    {
        var focuses = await bridge.GetListAsync<BridgeRecruitmentFocusDto>(
            BridgeQuery.FromHuman().List(ScoutingConstants.Focuses).WithHumanAndTeam().Props(ScoutingConstants.FocusProperties),
            cancellationToken);

        var mapped = focuses.Items.Select(focus => focus.Values.Adapt<RecruitmentFocus>()).ToList();
        removed.Flag(mapped);
        return mapped;
    }

    public async Task<ScoutedPlayerPage> GetPlayersAsync(
        ScoutingSource source,
        int? focusId,
        FocusPool pool,
        IReadOnlyCollection<AttributeDefinition> attributes,
        bool includeAbility,
        bool includeReport,
        int? take = null,
        CancellationToken cancellationToken = default,
        string? shortlist = null)
    {
        if (source != ScoutingSource.Shortlist)
        {
            return await GetCurrentPlayersAsync(source, focusId, pool, attributes, includeAbility, includeReport, take, cancellationToken);
        }

        var state = await ShortlistStateAsync(cancellationToken);
        var target = shortlist is null ? state.Selected : FindShortlist(state, shortlist);
        var previous = target is null ? null : PreviousShortlist(state, target);

        try
        {
            if (previous is not null && target is not null)
            {
                await SelectShortlistAsync(target, cancellationToken);
            }

            var page = await GetCurrentPlayersAsync(source, focusId, pool, attributes, includeAbility, includeReport, take, cancellationToken);
            var selected = (await ShortlistStateAsync(cancellationToken)).Selected;

            // The player table is read separately from the dropdown. If the selection changed, the page can't be
            // attributed to either shortlist with confidence.
            if (selected?.Index != target?.Index || selected?.DisplayString != target?.DisplayString)
            {
                throw new GameRejectedException("The selected shortlist changed while its players were being read. Try again.");
            }

            page.Shortlist = selected?.DisplayString;
            page.ShortlistSize = selected?.Adapt<Shortlist>().Players;
            return page;
        }
        finally
        {
            await RestoreShortlistAsync(previous);
        }
    }

    private async Task<ScoutedPlayerPage> GetCurrentPlayersAsync(
        ScoutingSource source,
        int? focusId,
        FocusPool pool,
        IReadOnlyCollection<AttributeDefinition> attributes,
        bool includeAbility,
        bool includeReport,
        int? take,
        CancellationToken cancellationToken)
    {
        var query = List(source, focusId, pool).WithHumanAndTeam().Props(PlayerPaths(attributes, includeAbility, includeReport));

        if (source == ScoutingSource.Search)
        {
            await FinishSearchAsync(cancellationToken);
        }

        var keys = vocabulary.KeysAsync(cancellationToken);
        var statusKeys = vocabulary.StatusKeysAsync(cancellationToken);
        var ineligibilityKeys = vocabulary.IneligibilityKeysAsync(cancellationToken);
        var players = bridge.GetListAsync<BridgeScoutedPlayerDto>(
            take is { } count ? query.Take(count) : query,
            cancellationToken,
            gapsExpected: true);
        var search = source == ScoutingSource.Search
            ? SearchStatusAsync(cancellationToken)
            : Task.FromResult<PlayerSearchStatus?>(null);

        await Task.WhenAll(keys, statusKeys, ineligibilityKeys, players, search);

        var list = await players;

        if (source == ScoutingSource.Search)
        {
            // In the game's order: a player's place in the results, for acting on him next.
            searchPositions.Remember(list.Items.Select(player => player.Values.Id).ToList());
        }

        return new ScoutedPlayerPage
        {
            Players = list.Items
                .Select(player => player.Values)
                .ToList()
                .BuildAdapter()
                .AddParameters(MappingConfig.TacticKeysParameter, await keys)
                .AddParameters(MappingConfig.StatusKeysParameter, await statusKeys)
                .AddParameters(MappingConfig.IneligibilityKeysParameter, await ineligibilityKeys)
                .AdaptToType<List<ScoutedPlayer>>(),
            Total = list.Total ?? list.Count,
            Search = await search
        };
    }

    // The game runs a search in steps, as its screen reads the results: each read of the list takes it further. Reading
    // its size (no players) until that holds steady lets a search left half run (after a load) finish first.
    private async Task FinishSearchAsync(CancellationToken cancellationToken)
    {
        var size = InSearch(BridgeQuery.FromHuman(), ScoutingConstants.PlayerSearch)
            .List(ScoutingConstants.PersonSearch)
            .WithHumanAndTeam()
            .Take(0)
            .Props([GameConstants.UniqueId]);
        int? previous = null;

        for (var read = 0; read < SearchSteps; read++)
        {
            var total = (await bridge.GetListAsync<BridgeScoutedPlayerDto>(size, cancellationToken, gapsExpected: true)).Total;

            if (total == previous)
            {
                return;
            }

            previous = total;
            await Task.Delay(SearchStepPause, cancellationToken);
        }
    }

    private async Task<PlayerSearchStatus?> SearchStatusAsync(CancellationToken cancellationToken)
    {
        var status = await bridge.GetRecordAsync<BridgeSearchStatusDto>(
            InSearch(BridgeQuery.FromHuman(), ScoutingConstants.PlayerSearch)
                .WithHumanAndTeam()
                .Props([ScoutingConstants.SearchStatus, ScoutingConstants.SearchInterest, ScoutingConstants.SearchAttributes]),
            cancellationToken);

        return status.Values.Adapt<PlayerSearchStatus>();
    }

    private static BridgeQuery List(ScoutingSource source, int? focusId, FocusPool pool)
    {
        return source switch
        {
            ScoutingSource.Shortlist => InSearch(BridgeQuery.FromHuman(), ScoutingConstants.ShortlistSearch)
                .List(ScoutingConstants.PersonSearch),
            ScoutingSource.Search => InSearch(BridgeQuery.FromHuman(), ScoutingConstants.PlayerSearch)
                .List(ScoutingConstants.PersonSearch),
            ScoutingSource.Focus => BridgeQuery.FromHuman().List(ScoutingConstants.FocusPlayers(
                focusId ?? throw new ArgumentNullException(nameof(focusId), "A focus's players need the focus's id."), pool)),
            _ => BridgeQuery.FromHuman().List(ScoutingConstants.Recommendations)
        };
    }

    /// <summary>
    /// The person search holding the shortlist (type 0) or the player search (type 1): the type goes along wherever a
    /// path goes through it.
    /// </summary>
    public static BridgeQuery InSearch(BridgeQuery query, int? searchType)
    {
        return searchType is { } type ? query.Context(ScoutingConstants.SearchType, type) : query;
    }

    private static List<string> PlayerPaths(IReadOnlyCollection<AttributeDefinition> attributes, bool includeAbility, bool includeReport)
    {
        var paths = new List<string>(ScoutingConstants.PlayerBasics);

        foreach (var attribute in attributes)
        {
            paths.Add(GameConstants.AttributeMin(attribute));
            paths.Add(GameConstants.AttributeMax(attribute));
        }

        if (includeAbility)
        {
            paths.Add(GameConstants.CurrentAbility);
            paths.Add(GameConstants.PotentialAbility);
        }

        if (includeReport)
        {
            paths.AddRange(ScoutingConstants.PlayerReport);
        }

        return paths;
    }
}
