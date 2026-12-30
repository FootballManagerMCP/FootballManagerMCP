using System.Globalization;
using System.Text.Json;
using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Domain.SetPieces;
using FootballManager.Infrastructure.Constants;
using FootballManager.Infrastructure.Dtos;
using FootballManager.Infrastructure.Dtos.SetPieces;

namespace FootballManager.Infrastructure.Clients;

// The orders on the set piece screen, read from its tables and changed with what its buttons send.
internal sealed class SetPieceOrdersBridgeClient(GameBridge bridge) : ISetPieceOrdersGameClient
{
    // The game shows a move a few frames after its event.
    private static readonly TimeSpan MoveTimeout = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan MovePoll = TimeSpan.FromMilliseconds(200);

    public IReadOnlyCollection<SetPieceType> SetPieces { get; } = SetPieceConstants.AttackingTypes.Keys.ToList();

    public async Task<SetPieceOrders> GetAsync(SetPieceType setPiece, CancellationToken cancellationToken = default)
    {
        // The user's current team's set pieces: make sure it's theirs (reading another team can switch it).
        await OwnTeam.RestoreAsync(bridge);

        var players = await PlayersAsync(cancellationToken);
        var left = await ReadAsync(
            setPiece, SetPieceOrder.LeftFootedTakers, [
                SetPieceConstants.TakersBy, SetPieceConstants.PlayersBy, SetPieceConstants.Takers, SetPieceConstants.JobGroups,
                SetPieceConstants.PenaltyTakers
            ],
            cancellationToken);
        var right = await ReadAsync(setPiece, SetPieceOrder.RightFootedTakers, [SetPieceConstants.Takers], cancellationToken);

        return new SetPieceOrders
        {
            TakersBy = left.TakersBy,
            PlayersBy = left.PlayersBy,
            LeftFootedTakers = Entries(left.Takers, players),
            RightFootedTakers = Entries(right.Takers, players),
            JobGroups = Entries(left.JobGroups, players),
            PenaltyTakers = Entries(left.PenaltyTakers, players),
            Jobs = (await JobRowsAsync(setPiece, cancellationToken)).Select(row => JobOf(row.Row, players)).ToList(),
            Squad = players.Keys.Select(index => PlayerEntry(index, players)).ToList()
        };
    }

    public async Task<List<SetPieceOrderEntry>> MoveUpAsync(
        SetPieceType setPiece, SetPieceOrder order, SetPieceOrderEntry entry, CancellationToken cancellationToken = default)
    {
        var (path, moveEvent) = Table(order);
        var before = await RowsAsync(setPiece, order, cancellationToken);
        var place = before.FindIndex(row => KeyOf(row) == entry.Key);

        if (place < 1 || before[place - 1].IsLocked == true)
        {
            throw new GameRejectedException($"{entry.Name} can't move up: the order changed in the meantime. Read it again.");
        }

        // As the arrows send it: the row, and its new place in the table.
        var data = string.Create(CultureInfo.InvariantCulture, $$"""{"Element": "@{{path}}[{{place}}]", "ElementIndex": {{place - 1}}}""");
        await SendAsync(On(setPiece, order), moveEvent, data, cancellationToken);

        return Entries(
            await ChangedAsync(before, () => RowsAsync(setPiece, order, cancellationToken), KeyOf, cancellationToken),
            await PlayersAsync(cancellationToken));
    }

    public async Task<List<SetPieceOrderEntry>> AddTakerAsync(
        SetPieceType setPiece, SetPieceOrder order, SetPieceOrderEntry player, CancellationToken cancellationToken = default)
    {
        var before = await RowsAsync(setPiece, order, cancellationToken);

        // The game's own number for the set piece comes from a row, the other foot's when this one has none.
        var otherFoot = order == SetPieceOrder.LeftFootedTakers ? SetPieceOrder.RightFootedTakers : SetPieceOrder.LeftFootedTakers;
        var type = TypeOf(before) ?? TypeOf(await RowsAsync(setPiece, otherFoot, cancellationToken))
            ?? throw new GameRejectedException("The set piece has no takers to add to. The user adds the first one on the game's screen.");

        var (path, _) = await PlayerPathAsync(setPiece, row => row.Group is not null, player, cancellationToken);
        var data = string.Create(
            CultureInfo.InvariantCulture,
            $$"""[{"SetPieceType": {{type}}, "SetPieceSide": "u:{{SetPieceConstants.NoSide}}", "Index": {{player.Key}}, "player": "@{{path}}"}]""");
        await SendAsync(
            On(setPiece, order),
            order == SetPieceOrder.LeftFootedTakers ? SetPieceConstants.AddLeftFooterEvent : SetPieceConstants.AddRightFooterEvent,
            data, cancellationToken);

        return Entries(
            await ChangedAsync(before, () => RowsAsync(setPiece, order, cancellationToken), KeyOf, cancellationToken),
            await PlayersAsync(cancellationToken));
    }

    public async Task<List<SetPieceOrderEntry>> RemoveTakerAsync(
        SetPieceType setPiece, SetPieceOrder order, SetPieceOrderEntry taker, CancellationToken cancellationToken = default)
    {
        var before = await RowsAsync(setPiece, order, cancellationToken);
        var place = before.FindIndex(row => KeyOf(row) == taker.Key);

        if (place < 0)
        {
            throw new GameRejectedException($"{taker.Name} can't be removed: the order changed in the meantime. Read it again.");
        }

        await bridge.WriteAsync<JsonElement>(
            On(setPiece, order).ToWrite(
                "/native", ("event", SetPieceConstants.RemoveTakerEvent), ("field", $"Data:@{SetPieceConstants.Takers}[{place}]"), ("template", "none")),
            cancellationToken);

        return Entries(
            await ChangedAsync(before, () => RowsAsync(setPiece, order, cancellationToken), KeyOf, cancellationToken),
            await PlayersAsync(cancellationToken));
    }

    public async Task<List<SetPieceOrderEntry>> MovePlayerUpAsync(
        SetPieceType setPiece, SetPieceOrderEntry group, SetPieceOrderEntry player, CancellationToken cancellationToken = default)
    {
        var (path, place) = await PlayerPathAsync(setPiece, row => row.Group == group.Key, player, cancellationToken);

        if (place < 1)
        {
            throw new GameRejectedException($"{player.Name} can't move up: the order changed in the meantime. Read it again.");
        }

        var before = await GroupPlayersAsync(setPiece, group, cancellationToken);
        var data = string.Create(CultureInfo.InvariantCulture, $$"""{"Element": "@{{path}}", "ElementIndex": {{place - 1}}}""");

        // The screen writes this one to the selected group, rather than sending an event.
        await bridge.WriteAsync<JsonElement>(
            On(setPiece, SetPieceOrder.JobGroups)
                .Context(SetPieceConstants.JobGroupContext, (long)group.Key)
                .ToWrite("/set", ("path", SetPieceConstants.JobGroupPlayerMove), ("data", data)),
            cancellationToken);

        var players = await PlayersAsync(cancellationToken);
        var now = await ChangedAsync(
            before, () => GroupPlayersAsync(setPiece, group, cancellationToken), row => row.Index ?? -1, cancellationToken);
        return now.Select(row => PlayerEntry(row.Index, players)).ToList();
    }

    public async Task<List<SetPiecePlayerJob>> SetJobAsync(
        SetPieceType setPiece, SetPiecePlayerJob player, string job, CancellationToken cancellationToken = default)
    {
        var before = await JobRowsAsync(setPiece, cancellationToken);
        var (path, row) = before.Find(entry => entry.Row.Player?.Index == player.Key);
        var option = row?.Options?.FindIndex(choice => choice.RowData?.DisplayValue == job && choice.Disabled != true) ?? -1;

        if (option < 0)
        {
            throw new GameRejectedException($"The game doesn't offer {player.PlayerName} the job {job} now. Read the jobs again.");
        }

        // As the job's dropdown sends it: the option chosen.
        var field = string.Create(CultureInfo.InvariantCulture, $"Data:@{path}.{SetPieceConstants.JobOptions}.{option}.RowData");
        await bridge.WriteAsync<JsonElement>(
            On(setPiece, SetPieceOrder.JobGroups).ToWrite(
                "/native", ("event", SetPieceConstants.JobChangedEvent), ("field", field), ("template", "none")),
            cancellationToken);

        var players = await PlayersAsync(cancellationToken);
        var now = await ChangedAsync(
            before, () => JobRowsAsync(setPiece, cancellationToken), entry => (entry.Row.Player?.Index, entry.Row.Job?.DisplayValue),
            cancellationToken);
        return now.Select(entry => JobOf(entry.Row, players)).ToList();
    }

    // Every player's row in the routine, with its path.
    private async Task<List<(string Path, BridgeRoutineJobDto Row)>> JobRowsAsync(SetPieceType setPiece, CancellationToken cancellationToken)
    {
        if (SetPieceConstants.WithoutJobs.Contains(setPiece))
        {
            return [];
        }

        var routine = await ReadAsync(
            setPiece, SetPieceOrder.JobGroups, [SetPieceConstants.InTheBox, SetPieceConstants.OutOfTheBox], cancellationToken);
        return [.. Rows(SetPieceConstants.InTheBox, routine.InTheBox), .. Rows(SetPieceConstants.OutOfTheBox, routine.OutOfTheBox)];
    }

    private static IEnumerable<(string Path, BridgeRoutineJobDto Row)> Rows(string list, List<BridgeRoutineCategoryDto>? categories)
    {
        return (categories ?? []).SelectMany((category, group) => (category.Jobs ?? []).Select((row, place) =>
            (string.Create(CultureInfo.InvariantCulture, $"{list}[{group}].{SetPieceConstants.CategoryJobs}.{place}"), row)));
    }

    private static SetPiecePlayerJob JobOf(BridgeRoutineJobDto row, Dictionary<int, BridgeSquadIdDto> players)
    {
        var player = PlayerEntry(row.Player?.Index, players);

        return new SetPiecePlayerJob
        {
            Key = player.Key,
            PlayerId = player.Id,
            PlayerName = player.Name,
            Job = row.Job?.DisplayValue,
            Options = (row.Options ?? [])
                .Where(option => option.RowData?.DisplayValue is not null)
                .Select(option => new SetPieceJobOption(option.RowData!.DisplayValue!, option.Disabled == true))
                .ToList()
        };
    }

    private Task SendAsync(BridgeQuery query, string name, string data, CancellationToken cancellationToken)
    {
        return bridge.WriteAsync<JsonElement>(
            query.ToWrite("/native", ("event", name), ("data", data), ("template", "none")), cancellationToken);
    }

    // The rows once they differ from those before a change, or as they are when the wait is over.
    private static async Task<List<TRow>> ChangedAsync<TRow, TKey>(
        List<TRow> before, Func<Task<List<TRow>>> read, Func<TRow, TKey> keyOf, CancellationToken cancellationToken)
    {
        var deadline = DateTime.UtcNow + MoveTimeout;

        while (true)
        {
            var now = await read();

            if (!now.Select(keyOf).SequenceEqual(before.Select(keyOf)) || DateTime.UtcNow > deadline)
            {
                return now;
            }

            await Task.Delay(MovePoll, cancellationToken);
        }
    }

    private async Task<List<BridgeReferenceDto>> GroupPlayersAsync(
        SetPieceType setPiece, SetPieceOrderEntry group, CancellationToken cancellationToken)
    {
        var groups = await RowsAsync(setPiece, SetPieceOrder.JobGroups, cancellationToken);

        return groups.Find(row => row.Group == group.Key)?.Players
            ?? throw new GameUnavailableException("The game didn't answer with the group's players. Try again.");
    }

    // A player's own record, as the groups of jobs list the squad, and his place in the first group that fits.
    private async Task<(string Path, int Place)> PlayerPathAsync(
        SetPieceType setPiece, Predicate<BridgeSetPieceOrderRowDto> fits, SetPieceOrderEntry player, CancellationToken cancellationToken)
    {
        var groups = await RowsAsync(setPiece, SetPieceOrder.JobGroups, cancellationToken);

        for (var group = 0; group < groups.Count; group++)
        {
            var place = fits(groups[group]) ? (groups[group].Players ?? []).FindIndex(row => row.Index == player.Key) : -1;

            if (place >= 0)
            {
                return (string.Create(CultureInfo.InvariantCulture, $"{SetPieceConstants.JobGroups}[{group}].Players.{place}"), place);
            }
        }

        throw new GameRejectedException($"The game doesn't list {player.Name} for set pieces.");
    }

    private static int? TypeOf(List<BridgeSetPieceOrderRowDto> takers)
    {
        return takers.Select(row => row.TakerType).FirstOrDefault(type => type is not null);
    }

    private async Task<List<BridgeSetPieceOrderRowDto>> RowsAsync(
        SetPieceType setPiece, SetPieceOrder order, CancellationToken cancellationToken)
    {
        var orders = await ReadAsync(setPiece, order, [Table(order).Path], cancellationToken);

        return orders.Takers ?? orders.JobGroups ?? orders.PenaltyTakers
            ?? throw new GameUnavailableException("The game didn't answer with the set piece order. Try again.");
    }

    private async Task<BridgeSetPieceOrdersDto> ReadAsync(
        SetPieceType setPiece, SetPieceOrder order, string[] paths, CancellationToken cancellationToken)
    {
        var record = await bridge.GetRecordAnsweredAsync<BridgeSetPieceOrdersDto>(On(setPiece, order).Props(paths), cancellationToken);

        // An order that didn't come isn't an empty one.
        return record.Pending is null or []
            ? record.Values
            : throw new GameUnavailableException("The game didn't answer with every set piece order. Try again.");
    }

    // Rows name players by database index.
    private async Task<Dictionary<int, BridgeSquadIdDto>> PlayersAsync(CancellationToken cancellationToken)
    {
        return (await bridge.GetSquadAsync<BridgeSquadIdDto>([GameConstants.UniqueId, GameConstants.Name], cancellationToken)).Items
            .Where(player => player.Source?.Index is not null)
            .GroupBy(player => player.Source!.Index!.Value)
            .ToDictionary(group => group.Key, group => group.First().Values);
    }

    // The locked group is left out: it can't be moved.
    private static List<SetPieceOrderEntry> Entries(List<BridgeSetPieceOrderRowDto>? rows, Dictionary<int, BridgeSquadIdDto> players)
    {
        return (rows ?? [])
            .Where(row => row.IsLocked != true)
            .Select(row => new SetPieceOrderEntry
            {
                Key = KeyOf(row),
                Id = row.Group ?? players.GetValueOrDefault(KeyOf(row))?.Id,
                Name = row.Name ?? NameOf(row.Player?.Index, players),
                Players = (row.Players ?? []).Select(player => PlayerEntry(player.Index, players)).ToList()
            })
            .ToList();
    }

    private static int KeyOf(BridgeSetPieceOrderRowDto row)
    {
        return row.Group ?? row.Player?.Index ?? -1;
    }

    // A player the squad doesn't list (one just gone) is named by the index, rather than left out.
    private static string NameOf(int? index, Dictionary<int, BridgeSquadIdDto> players)
    {
        return players.GetValueOrDefault(index ?? -1)?.Name ?? $"#{index}";
    }

    private static SetPieceOrderEntry PlayerEntry(int? index, Dictionary<int, BridgeSquadIdDto> players)
    {
        return new SetPieceOrderEntry
        {
            Key = index ?? -1, Id = players.GetValueOrDefault(index ?? -1)?.Id, Name = NameOf(index, players)
        };
    }

    private static (string Path, string MoveEvent) Table(SetPieceOrder order)
    {
        return order switch
        {
            SetPieceOrder.JobGroups => (SetPieceConstants.JobGroups, SetPieceConstants.JobGroupMoveEvent),
            SetPieceOrder.PenaltyTakers => (SetPieceConstants.PenaltyTakers, SetPieceConstants.PenaltyTakerMoveEvent),
            _ => (SetPieceConstants.Takers, SetPieceConstants.TakerMoveEvent)
        };
    }

    private static BridgeQuery On(SetPieceType setPiece, SetPieceOrder order)
    {
        return BridgeQuery.FromHuman()
            .Base(SetPieceConstants.SetPieces)
            .Context(TacticConstants.TacticFlag, true)
            .Context(SetPieceConstants.TypeContext, SetPieceConstants.AttackingTypes[setPiece])
            .Context(SetPieceConstants.ScenarioContext, (long)SetPieceConstants.AttackingScenario)
            .Context(
                SetPieceConstants.SideContext,
                order == SetPieceOrder.RightFootedTakers ? SetPieceConstants.RightSide : SetPieceConstants.LeftSide)
            .WithHumanAndTeam();
    }
}
