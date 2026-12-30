using System.Globalization;
using System.Text.Json;
using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Domain.SetPieces;
using FootballManager.Infrastructure.Constants;
using FootballManager.Infrastructure.Dtos;
using FootballManager.Infrastructure.Dtos.SetPieces;

namespace FootballManager.Infrastructure.Clients;

// The orders on the set piece screen, read from its tables and changed with the events their arrows send.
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
            PenaltyTakers = Entries(left.PenaltyTakers, players)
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
        await bridge.WriteAsync<JsonElement>(
            On(setPiece, order).ToWrite("/native", ("event", moveEvent), ("data", data), ("template", "none")), cancellationToken);

        var players = await PlayersAsync(cancellationToken);
        var deadline = DateTime.UtcNow + MoveTimeout;

        while (true)
        {
            var now = await RowsAsync(setPiece, order, cancellationToken);

            if (!now.Select(KeyOf).SequenceEqual(before.Select(KeyOf)) || DateTime.UtcNow > deadline)
            {
                return Entries(now, players);
            }

            await Task.Delay(MovePoll, cancellationToken);
        }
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
        return (await bridge.GetRecordAsync<BridgeSetPieceOrdersDto>(On(setPiece, order).Props(paths), cancellationToken)).Values;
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
                Name = row.Name ?? NameOf(row.Player, players),
                Players = (row.Players ?? []).Select(player => NameOf(player, players)).ToList()
            })
            .ToList();
    }

    private static int KeyOf(BridgeSetPieceOrderRowDto row)
    {
        return row.Group ?? row.Player?.Index ?? -1;
    }

    // A player the squad doesn't list (one just gone) is named by the index, rather than left out.
    private static string NameOf(BridgeReferenceDto? player, Dictionary<int, BridgeSquadIdDto> players)
    {
        return players.GetValueOrDefault(player?.Index ?? -1)?.Name ?? $"#{player?.Index}";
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
