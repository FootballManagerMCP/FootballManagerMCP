using System.Text.Json;
using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Domain.Staff;
using FootballManager.Infrastructure.Constants;
using FootballManager.Infrastructure.Dtos.Staff;

namespace FootballManager.Infrastructure.Clients;

internal sealed class StaffInterestBridgeClient(GameBridge bridge) : IStaffInterestGameClient
{
    private const int StaffSearch = 2;
    private const int FirstTeam = 1;
    private const int Reserves = 3;
    private const int YouthTeam = 4;
    private const string Options = "FilterExcludeOptionsList";

    public Task<StaffInterestState> GetAsync(CancellationToken cancellationToken) =>
        ReadAsync(cancellationToken);

    public async Task<StaffInterestState> SetAsync(StaffInterest interest, CancellationToken cancellationToken)
    {
        var current = await ReadAsync(cancellationToken);
        if (current.Interest == interest)
        {
            return current;
        }

        await SearchEventAsync(PlayerSearchConstants.StoreEvent, null, cancellationToken);
        try
        {
            foreach (var type in Changes(current.Interest, interest))
            {
                // The ID is shared by all three options. FM wants the reference selected by Type.
                var path = On(PlayerSearchConstants.Filter).ToWrite("/native",
                    ("event", "EventFmxFilterSelectedExcludeOption"), ("field", $"Data:@{Options}[Type={type}]"),
                    ("template", "none"), ("hold", PlayerSearchConstants.HoldMs));
                await bridge.WriteAsync<JsonElement>(path, cancellationToken);
            }

            if ((await ReadAsync(cancellationToken)).Interest != interest)
            {
                throw new GameRejectedException("FM did not select the requested staff interest options.");
            }
        }
        catch
        {
            await SearchEventAsync(PlayerSearchConstants.RestoreEvent, false, CancellationToken.None);
            throw;
        }

        await SearchEventAsync(PlayerSearchConstants.RestoreEvent, true, cancellationToken);
        // The game rebuilds the result list asynchronously after applying the filter.
        StaffInterestState? previous = null;
        for (var attempt = 0; attempt < 12; attempt++)
        {
            await Task.Delay(250, cancellationToken);
            var state = await ReadAsync(cancellationToken);
            if (state.Interest == interest && state == previous)
            {
                return state;
            }

            previous = state;
        }

        throw new GameUnavailableException("The staff search did not settle on the requested interest filter.");
    }

    private static BridgeQuery On(string path) => BridgeQuery.FromHuman()
        .Context(ScoutingConstants.SearchType, StaffSearch).Base(path).WithHumanAndTeam();

    private Task SearchEventAsync(string name, bool? apply, CancellationToken cancellationToken) =>
        bridge.WriteAsync<JsonElement>(On(PlayerSearchConstants.Search).ToWrite("/native",
            ("event", name), apply is null ? ("data", "null") : ("field", apply.Value ? "Data:true" : "Data:false"),
            ("template", "none")), cancellationToken);

    private async Task<StaffInterestState> ReadAsync(CancellationToken cancellationToken)
    {
        var query = On(PlayerSearchConstants.Search).Props([$"PersonFilter.{Options}", "PersonListCount"]);
        var record = await bridge.GetRecordAsync<BridgeStaffInterestDto>(query, cancellationToken);
        if (record.Pending is { Count: > 0 })
        {
            record = await bridge.GetRecordAsync<BridgeStaffInterestDto>(query, cancellationToken);
        }

        return Decode(record.Values);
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
