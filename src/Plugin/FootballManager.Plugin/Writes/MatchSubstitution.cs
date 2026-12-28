using FM.GamePlugin;
using FootballManager.Plugin.Data;
using FootballManager.Plugin.Inspection;
using SI.Core;

namespace FootballManager.Plugin.Writes;

// Makes substitutions in the user's match the way the match's tactics screen does, as recorded on FM27 during a live
// cup match: opening the screen sends EventFmxMakingTacticalChanges, dragging a player on the pitch onto a substitute
// sends EventFmxSwapPlayers, and closing it with the changes confirmed sends EventFmxConfirmTacticalChanges (true) then
// EventFmxTacticsScreenClosed. Every event targets the match tactic (MatchTactic), and several swaps go under one
// confirm. The game makes the substitutions at the next stoppage, as it does for a click; the match tactic shows them
// at once. The first event also makes the game open its tactics screen, which has to be closed (MatchTacticsScreen).
//
// A swap's record, as the screen sent it (plain Records, fields in this order):
//   {DragData: {DragData: the player going off (a person reference), DragDropExtraData1: true,
//               DragDropExtraData3: true, DragDropExtraData2: his selection index},
//    DropData: {DropData: the substitute, the same three extras with the substitute's selection index}}
// The pre-match drag (LineupMover) sends a position mask and an unsigned 1 in DragDropExtraData3; during a match it's
// the players and a boolean. DragDropExtraData1 was true with the screen on its in-possession view, where it opens.
//
// A player is on the pitch when his selection index has a position. A substitute who comes on keeps his index and takes
// the position of the player he replaces; the player going off keeps his with no position (0). So a substitute can come
// on when his index (11 on) has a player and no position. One who has come on and gone off again looks the same: that
// rule and the number of substitutions left are the game's to enforce.
internal static class MatchSubstitution
{
    private const string PlayerPath = "PlayerFromTeamSelectionIndex";
    private const string PlayerIdPath = "PlayerFromTeamSelectionIndex.UniqueId";
    private const string PlayerNamePath = "PlayerFromTeamSelectionIndex.Name";
    private const string PositionPath = "PositionValue";

    private const string DragDataField = "DragData";
    private const string DropDataField = "DropData";
    private const string InPossessionField = "DragDropExtraData1";
    private const string ExtraField = "DragDropExtraData3";
    private const string IndexField = "DragDropExtraData2";

    // Time between the events, as a screen leaves frames between them, and for the game to take the last one.
    private static readonly TimeSpan StepDelay = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan SettleTime = TimeSpan.FromMilliseconds(500);

    /// <summary>Takes off the player at each pair's first selection index and brings on the substitute at its second.
    /// Only describes what it would send unless told to send.</summary>
    public static async Task<string> SubstituteAsync(IReadOnlyList<(int Off, int On)> pairs, bool send, TimeSpan timeout)
    {
        Validate(pairs);

        var (tactic, contexts) = await MatchTactic.ResolveAsync(timeout);
        var indexes = pairs.SelectMany(pair => new[] { pair.Off, pair.On }).ToList();
        var before = await ReadPlacesAsync(tactic, contexts, indexes, timeout);

        foreach (var (off, on) in pairs)
        {
            EnsureOnPitch(before[off]);
            EnsureOnBench(before[on]);
        }

        var swaps = await MainThreadDispatcher.RunAsync(() => pairs
            .Select(pair => Swap(before[pair.Off], before[pair.On]))
            .Select(swap => new Dictionary<string, object?>
            {
                ["data"] = TypedValueReader.Read(swap),
                ["shape"] = TypedValueShape.Describe(swap)
            })
            .ToList());

        Dictionary<int, Place>? after = null;
        bool? screenLeftOpen = null;

        if (send)
        {
            // The user's own, with changes they may not have finished: it isn't this one's to close.
            var usersScreen = await MatchTacticsScreen.IsOpenAsync();

            await MainThreadDispatcher.RunAsync(() => Send(InteropEventIDs.EventFmxMakingTacticalChanges, tactic, null));

            foreach (var (off, on) in pairs)
            {
                await Task.Delay(StepDelay);
                await MainThreadDispatcher.RunAsync(() => Send(InteropEventIDs.EventFmxSwapPlayers, tactic, Swap(before[off], before[on])));
            }

            await Task.Delay(StepDelay);
            await MainThreadDispatcher.RunAsync(() => Send(InteropEventIDs.EventFmxConfirmTacticalChanges, tactic, TypedValue.Create(true)));
            await MainThreadDispatcher.RunAsync(() => Send(InteropEventIDs.EventFmxTacticsScreenClosed, tactic, null));

            await Task.Delay(SettleTime);
            after = await ReadPlacesAsync(tactic, contexts, indexes, timeout);

            // Left open, it slows the match down until someone closes it.
            screenLeftOpen = usersScreen || await MatchTacticsScreen.CloseIfOpenedAsync();
        }

        return Json.Serialize(new Dictionary<string, object?>
        {
            ["events"] = new[]
            {
                nameof(InteropEventIDs.EventFmxMakingTacticalChanges), nameof(InteropEventIDs.EventFmxSwapPlayers),
                nameof(InteropEventIDs.EventFmxConfirmTacticalChanges), nameof(InteropEventIDs.EventFmxTacticsScreenClosed)
            },
            ["sent"] = send,
            ["tacticsScreenOpen"] = screenLeftOpen,
            ["substitutions"] = pairs.Select((pair, i) => new Dictionary<string, object?>
            {
                ["off"] = Describe(before[pair.Off], after?.GetValueOrDefault(pair.Off)),
                ["on"] = Describe(before[pair.On], after?.GetValueOrDefault(pair.On)),
                ["swap"] = swaps[i]
            }).ToList()
        });
    }

    private static void Validate(IReadOnlyList<(int Off, int On)> pairs)
    {
        if (pairs.Count == 0)
        {
            throw new ArgumentException("Name the substitutions: off=<selection index>&on=<substitute's selection index>.");
        }

        foreach (var (off, on) in pairs)
        {
            if (off is < 0 or > MatchTactic.LastSelectionIndex)
            {
                throw new ArgumentException($"off is a selection index, 0 to {MatchTactic.LastSelectionIndex}; got {off}.");
            }

            if (on is < MatchTactic.FirstSubstituteIndex or > MatchTactic.LastSelectionIndex)
            {
                throw new ArgumentException(
                    $"on is a substitute's selection index, {MatchTactic.FirstSubstituteIndex} to {MatchTactic.LastSelectionIndex}; got {on}.");
            }
        }

        var indexes = pairs.SelectMany(pair => new[] { pair.Off, pair.On }).ToList();

        if (indexes.Distinct().Count() != indexes.Count)
        {
            throw new ArgumentException("Each player can only be in one substitution.");
        }
    }

    private static void EnsureOnPitch(Place place)
    {
        if (!place.PositionAnswered)
        {
            throw new ArgumentException($"The game didn't give the position of selection index {place.Index}. Try again.");
        }

        if (place.Player is null || place.Position is null or 0)
        {
            throw new ArgumentException($"Selection index {place.Index} has no player on the pitch.");
        }
    }

    private static void EnsureOnBench(Place place)
    {
        if (!place.PositionAnswered)
        {
            throw new ArgumentException($"The game didn't give the position of selection index {place.Index}. Try again.");
        }

        if (place.Player is null)
        {
            throw new ArgumentException($"Selection index {place.Index} has no substitute.");
        }

        if (place.Position is not (null or 0))
        {
            throw new ArgumentException($"The substitute at selection index {place.Index} is already on the pitch.");
        }
    }

    // Main thread.
    private static bool Send(InteropEventIDs id, TypedValue tactic, TypedValue? data)
    {
        MatchTactic.Send(id, tactic, data);
        return true;
    }

    // Main thread: the record dragging the player off onto the substitute sends.
    private static TypedValue Swap(Place off, Place on)
    {
        var drag = new Record();
        drag.Add(Id(DragDataField), TypedValue.CreateCopyFrom(off.Player!));
        AddExtras(drag, off.Index);

        var drop = new Record();
        drop.Add(Id(DropDataField), TypedValue.CreateCopyFrom(on.Player!));
        AddExtras(drop, on.Index);

        var record = new Record();
        record.Add(Id(DragDataField), TypedValue.Create<Record>(drag));
        record.Add(Id(DropDataField), TypedValue.Create<Record>(drop));

        return TypedValue.Create<Record>(record);
    }

    private static void AddExtras(Record record, int index)
    {
        record.Add(Id(InPossessionField), TypedValue.Create(true));
        record.Add(Id(ExtraField), TypedValue.Create(true));
        record.Add(Id(IndexField), TypedValue.Create(index));
    }

    // Each selection index's player and position on the match tactic, on its in-possession view.
    private static async Task<Dictionary<int, Place>> ReadPlacesAsync(
        TypedValue tactic, IReadOnlyList<RequestContext> contexts, IReadOnlyList<int> indexes, TimeSpan timeout)
    {
        var captures = new Dictionary<string, PropertyCapture> { [PlayerPath] = PropertyCapture.Value };

        var places = await MainThreadDispatcher.RunAcrossFramesAsync(
            () => PropertyRequest.StartAll(
                indexes.Select(i => (tactic, (IReadOnlyList<RequestContext>)
                [
                    .. contexts,
                    new ContextLiteral("InPossession", true).ToRequestContext(),
                    new ContextLiteral("TeamSelectionIndex", i).ToRequestContext()
                ])),
                [PositionPath, PlayerPath, PlayerIdPath, PlayerNamePath],
                captures),
            requests => requests.All(r => r.IsComplete),
            requests => requests.Select((r, i) =>
            {
                var bindings = r.FinishWithCaptures();
                var position = bindings[0];
                var player = bindings[1];

                return new Place(
                    indexes[i],
                    TypedValueReader.AsReference(player.CapturedValue) is null ? null : player.CapturedValue,
                    bindings[2].Value,
                    bindings[3].Value,
                    position.Received,
                    position.Value is null ? null : Convert.ToInt64(position.Value));
            }).ToList(),
            timeout);

        return places.ToDictionary(place => place.Index);
    }

    private static Dictionary<string, object?> Describe(Place before, Place? after)
    {
        var described = new Dictionary<string, object?>
        {
            ["index"] = before.Index,
            ["playerId"] = before.PlayerId,
            ["name"] = before.Name,
            ["position"] = before.Position
        };

        if (after is not null)
        {
            described["after"] = new Dictionary<string, object?>
            {
                ["playerId"] = after.PlayerId,
                ["name"] = after.Name,
                ["position"] = after.Position
            };
        }

        return described;
    }

    private static uint Id(string property)
    {
        return IdentifierCatalog.TryIdOf(property) ?? throw new InvalidOperationException($"The game has no property named {property}.");
    }

    private sealed record Place(int Index, TypedValue? Player, object? PlayerId, object? Name, bool PositionAnswered, long? Position);
}
