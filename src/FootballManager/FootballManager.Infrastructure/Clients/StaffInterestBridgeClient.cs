using System.Globalization;
using System.Text.Json;
using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Domain.Staff;
using FootballManager.Infrastructure.Constants;
using FootballManager.Infrastructure.Dtos.Staff;

namespace FootballManager.Infrastructure.Clients;

internal sealed class StaffInterestBridgeClient(GameBridge bridge) : IStaffInterestGameClient, IStaffSearchGameClient
{
    internal const int StaffSearch = 2;
    private const int FirstTeam = 1;
    private const int Reserves = 3;
    private const int YouthTeam = 4;
    private const string Options = "FilterExcludeOptionsList";

    public async Task<StaffInterestState> GetAsync(CancellationToken cancellationToken)
    {
        var current = await ReadSearchAsync(cancellationToken);
        return new StaffInterestState(current.Filters.Interest, current.PeopleFound);
    }

    public async Task<StaffInterestState> SetAsync(StaffInterest interest, CancellationToken cancellationToken)
    {
        var current = await ReadSearchAsync(cancellationToken);
        var state = await ApplyAsync(current.Filters with { Interest = interest }, cancellationToken);
        return new StaffInterestState(state.Filters.Interest, state.PeopleFound);
    }

    public Task<List<StaffCandidate>> ReadPageAsync(int offset, int count, int available, CancellationToken cancellationToken) =>
        StaffSearchRows.ReadAsync(bridge, offset, count, available, cancellationToken);

    public async Task<StaffSearchState> ApplyAsync(StaffSearchFilters filters, CancellationToken cancellationToken)
    {
        var current = await ReadSearchAsync(cancellationToken);
        if (current.Filters == filters)
        {
            return current;
        }

        await SearchEventAsync(PlayerSearchConstants.StoreEvent, null, cancellationToken);
        try
        {
            if (filters.Role != current.Filters.Role)
            {
                await SelectAsync("FilterRuleStaffRole", (int)filters.Role, cancellationToken);
            }

            if (filters.Employment != current.Filters.Employment)
            {
                await SelectAsync("FilterRuleEmployed", (int)filters.Employment, cancellationToken);
            }

            foreach (var type in Changes(current.Filters.Interest, filters.Interest))
            {
                // The ID is shared by all three options. FM wants the reference selected by Type.
                var path = On(PlayerSearchConstants.Filter).ToWrite("/native",
                    ("event", "EventFmxFilterSelectedExcludeOption"), ("field", $"Data:@{Options}[Type={type}]"),
                    ("template", "none"), ("hold", PlayerSearchConstants.HoldMs));
                await bridge.WriteAsync<JsonElement>(path, cancellationToken);
            }

            if ((await ReadSearchAsync(cancellationToken)).Filters != filters)
            {
                throw new GameRejectedException("FM did not select the requested staff search filters.");
            }
        }
        catch
        {
            await SearchEventAsync(PlayerSearchConstants.RestoreEvent, false, CancellationToken.None);
            throw;
        }

        await SearchEventAsync(PlayerSearchConstants.RestoreEvent, true, cancellationToken);
        // The game rebuilds the result list asynchronously after applying the filter.
        StaffSearchState? previous = null;
        for (var attempt = 0; attempt < 12; attempt++)
        {
            await Task.Delay(250, cancellationToken);
            var state = await ReadSearchAsync(cancellationToken);
            if (state.Filters == filters && state == previous)
            {
                return state;
            }

            previous = state;
        }

        throw new GameUnavailableException("The staff search did not settle on the requested filters.");
    }

    private static BridgeQuery On(string path) => BridgeQuery.FromHuman()
        .Context(ScoutingConstants.SearchType, StaffSearch).Base(path).WithHumanAndTeam();

    private Task SearchEventAsync(string name, bool? apply, CancellationToken cancellationToken) =>
        bridge.WriteAsync<JsonElement>(On(PlayerSearchConstants.Search).ToWrite("/native",
            ("event", name), apply is null ? ("data", "null") : ("field", apply.Value ? "Data:true" : "Data:false"),
            ("template", "none")), cancellationToken);

    private Task SelectAsync(string rule, int id, CancellationToken cancellationToken) =>
        bridge.WriteAsync<JsonElement>(On($"{PlayerSearchConstants.Filter}.{rule}").ToWrite("/native",
            ("event", PlayerSearchConstants.ValueEvent), ("field", $"Data:u:{id.ToString(CultureInfo.InvariantCulture)}"),
            ("template", "none"), ("hold", PlayerSearchConstants.HoldMs)), cancellationToken);

    public async Task<StaffSearchState> ReadSearchAsync(CancellationToken cancellationToken)
    {
        var query = On(PlayerSearchConstants.Search).Props([
            $"PersonFilter.{Options}", "PersonListCount",
            "PersonFilter.FilterRuleStaffRole.FilterValue.ID", "PersonFilter.FilterRuleEmployed.FilterValue.ID"
        ]);
        var record = await bridge.GetRecordAsync<BridgeStaffInterestDto>(query, cancellationToken);
        if (record.Pending is { Count: > 0 })
        {
            record = await bridge.GetRecordAsync<BridgeStaffInterestDto>(query, cancellationToken);
        }

        var state = Decode(record.Values);
        if (record.Values.Role is not int role || record.Values.Employment is not int employment ||
            !Enum.IsDefined((StaffSearchRole)role) || !Enum.IsDefined((StaffEmployment)employment))
        {
            throw new GameUnavailableException("FM did not return a known staff role and employment selection.");
        }

        return new StaffSearchState(
            new StaffSearchFilters((StaffSearchRole)role, (StaffEmployment)employment, state.Interest), state.PeopleFound);
    }

    internal static StaffInterestState Decode(BridgeStaffInterestDto values)
    {
        var rows = values.Options;
        if (values.PersonListCount is not int count || rows is not { Count: 3 } ||
            rows.Any(row => row.PropertyValue is null) ||
            !rows.Select(row => row.Type).ToHashSet().SetEquals([FirstTeam, Reserves, YouthTeam]))
        {
            throw new GameUnavailableException("FM did not return the staff search count and all three interest options.");
        }

        bool Selected(int type) => rows.Single(row => row.Type == type).PropertyValue == true;
        return new StaffInterestState(new StaffInterest(Selected(FirstTeam), Selected(Reserves), Selected(YouthTeam)), count);
    }

    internal static IEnumerable<int> Changes(StaffInterest current, StaffInterest wanted)
    {
        // Enable the new teams first so switching teams never temporarily clears every selection.
        return new[]
        {
            (Type: FirstTeam, Before: current.FirstTeam, After: wanted.FirstTeam),
            (Type: Reserves, Before: current.Reserves, After: wanted.Reserves),
            (Type: YouthTeam, Before: current.YouthTeam, After: wanted.YouthTeam)
        }.Where(team => team.Before != team.After).OrderByDescending(team => team.After).Select(team => team.Type);
    }
}
