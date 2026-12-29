using System.Globalization;
using System.Text.Json;
using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Domain.Tactics;
using FootballManager.Domain.Tactics.Editing;
using FootballManager.Infrastructure.Constants;
using FootballManager.Infrastructure.Dtos;
using FootballManager.Infrastructure.Dtos.Tactics;
using FootballManager.Infrastructure.Dtos.Tactics.Editing;
using FootballManager.Infrastructure.Mappings;
using Mapster;
using static FootballManager.Infrastructure.Clients.OptionValues;

namespace FootballManager.Infrastructure.Clients;

// Edits the active tactic through the plugin, the way the tactics screen's own controls do: each setting is the
// screen's binding or event, given the game's id for the key asked for. Every write reads the value back, so the
// answer says what the game holds, not what was sent.
internal sealed class TacticEditorBridgeClient(
    GameBridge bridge, GameVocabulary vocabulary, TeamInstructionReader teamInstructionReader,
    PlayerInstructionReader playerInstructionReader) : ITacticEditorGameClient
{
    private const int SlotCount = 3;
    private const int LineupSize = 11;

    // A slot switch, or a step of the tactic creator, shows a few frames after its event.
    private static readonly TimeSpan EventTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan EventPoll = TimeSpan.FromMilliseconds(250);

    private Task<List<PickablePlayer>>? _squad;

    public async Task<TacticOptions> GetOptionsAsync(CancellationToken cancellationToken = default)
    {
        var keys = vocabulary.KeysAsync(cancellationToken);
        var playerInstructions = vocabulary.PlayerInstructionsAsync(cancellationToken);
        var settings = SettingsAsync(cancellationToken);
        var teamInstructions = teamInstructionReader.ReadAsync(cancellationToken);
        var withBall = FormationChoiceAsync(inPossession: true, cancellationToken);
        var withoutBall = FormationChoiceAsync(inPossession: false, cancellationToken);

        await Task.WhenAll(keys, playerInstructions, settings, teamInstructions, withBall, withoutBall);

        var names = await keys;
        var current = await settings;

        return new TacticOptions
        {
            ActiveSlot = (current.CurrentSlot ?? 0) + 1,
            Style = Key(names.Styles, Unwrap(current.Style)?.PropertyValue),
            Styles = Choices(current.StyleOptions, names.Styles),
            Mentality = Key(names.Mentalities, current.Mentality),
            Mentalities = Choices(current.MentalityOptions, names.Mentalities),
            Formation = new ByPhase<string>
            {
                InPossession = Key(names.Formations, (await withBall).Formation),
                OutOfPossession = Key(names.Formations, (await withoutBall).Formation)
            },
            Formations = new ByPhase<List<TacticOption>>
            {
                InPossession = Choices(Leaves((await withBall).Options), names.Formations),
                OutOfPossession = Choices(Leaves((await withoutBall).Options), names.Formations)
            },
            TeamInstructions = await teamInstructions,
            PlayerInstructions = (await playerInstructions).Where(group => group.Group is not null).Adapt<List<PlayerInstructionGroup>>(),
            Roles = new ByPhase<List<string>>
            {
                InPossession = names.InPossessionRoles.Values.ToList(),
                OutOfPossession = names.OutOfPossessionRoles.Values.ToList()
            }
        };
    }

    public async Task<EditableTactic> GetTacticAsync(CancellationToken cancellationToken = default)
    {
        // Edits go to the user's current team's tactic: make sure it's theirs (reading another team can switch it).
        await OwnTeam.RestoreAsync(bridge);

        var keys = vocabulary.KeysAsync(cancellationToken);
        var settings = SettingsAsync(cancellationToken);
        var instructions = teamInstructionReader.ReadAsync(cancellationToken);
        var squad = SquadAsync(cancellationToken);
        var human = bridge.GetRecordAsync<BridgeHumanDto>(BridgeQuery.FromHuman().Props([GameConstants.ClubId]), cancellationToken);
        var formationWithBall = FormationAsync(inPossession: true, cancellationToken);
        var formationWithoutBall = FormationAsync(inPossession: false, cancellationToken);
        var withBall = LineupAsync(inPossession: true, cancellationToken);
        var withoutBall = LineupAsync(inPossession: false, cancellationToken);
        var selection = SelectionAsync(cancellationToken);

        await Task.WhenAll(keys, settings, instructions, squad, human, formationWithBall, formationWithoutBall, withBall, withoutBall, selection);

        // The squad by database index, which is how the matchday squad's places name their players.
        var byDatabaseIndex = (await squad)
            .Where(player => player.DatabaseIndex is not null)
            .GroupBy(player => player.DatabaseIndex!.Value)
            .ToDictionary(group => group.Key, group => group.First());

        // Without a club of their own (a national team only), nobody is on loan from the user.
        var ownClub = (await human).Values.ClubId is > 0 and var club ? club : (int?)null;

        var names = await keys;
        var current = await settings;
        var inPossession = (await withBall).Items;
        var outOfPossession = (await withoutBall).Items;

        return new EditableTactic
        {
            ActiveSlot = (current.CurrentSlot ?? 0) + 1,
            Slots = Enumerable.Range(1, SlotCount).Where(slot => HoldsTactic(current, slot)).ToList(),
            Style = Key(names.Styles, Unwrap(current.Style)?.PropertyValue),
            Mentality = Key(names.Mentalities, current.Mentality),
            Formation = new ByPhase<string>
            {
                InPossession = Key(names.Formations, await formationWithBall),
                OutOfPossession = Key(names.Formations, await formationWithoutBall)
            },
            TeamInstructions = (await instructions).ToDictionary(instruction => instruction.Key, instruction => instruction.Current),

            // Both phases answer in lineup order, one row per slot.
            Lineup = Enumerable.Range(0, Math.Min(inPossession.Count, outOfPossession.Count))
                .Select(index => Slot(index, inPossession[index].Values, outOfPossession[index].Values, names))
                .ToList(),
            Bench = (await selection)
                .Where(place => place.Index >= TacticConstants.FirstBenchIndex)
                .OrderBy(place => place.Index)
                .Select(place => place.Player?.Index is { } dbIndex && byDatabaseIndex.TryGetValue(dbIndex, out var player)
                    ? new BenchPlace { Index = place.Index!.Value, PlayerId = player.Id, PlayerName = player.Name }
                    : new BenchPlace { Index = place.Index!.Value })
                .ToList(),
            Squad = (await squad)
                .GroupBy(player => player.Id)
                .ToDictionary(group => group.Key, group => group.First().Name),
            OnLoanElsewhere = (await squad)
                .Where(player => ownClub is not null && player.ClubId is > 0 && player.ClubId != ownClub)
                .Select(player => player.Id)
                .ToHashSet()
        };
    }

    public async Task<List<RoleRating>> GetRolesAsync(
        int playerId, PitchPosition position, bool inPossession, CancellationToken cancellationToken = default)
    {
        var player = await PlayerAsync(playerId, cancellationToken);

        // The player's role table at the position, as the game's role fit screens read it.
        var answer = await bridge.GetListAsync<BridgeRoleFitPlayerDto>(
            BridgeQuery.FromHuman()
                .List($"{player.TeamPath}.{TacticConstants.PlayersFromTeam}")
                .Index(player.ListIndex)
                .Context(TacticConstants.PositionMask, PositionMasks.Of(position))
                .Context(TacticConstants.InPossession, inPossession)
                .WithHumanAndTeam()
                .Props([TacticConstants.RoleTable]),
            cancellationToken,
            gapsExpected: true);

        var names = await vocabulary.KeysAsync(cancellationToken);

        return (answer.Items.FirstOrDefault()?.Values.Roles ?? [])
            .Where(row => row.TacticsRoleId is not null)
            .BuildAdapter()
            .AddParameters(MappingConfig.RoleKeysParameter, names.Roles(inPossession))
            .AdaptToType<List<RoleRating>>();
    }

    public async Task<Dictionary<string, PlayerInstructionSetting>> GetPlayerInstructionsAsync(
        int index, bool inPossession, CancellationToken cancellationToken = default)
    {
        var held = await playerInstructionReader.ReadAsync(index, inPossession, cancellationToken);

        return held.ToDictionary(
            setting => setting.Group.Group!,
            setting => new PlayerInstructionSetting(PlayerInstructionReader.OptionKey(setting.Group, setting.Option), setting.Locked));
    }

    public async Task SwitchSlotAsync(int slot, CancellationToken cancellationToken = default)
    {
        await bridge.WriteAsync<JsonElement>(
            OnTacticForWrite().ToWrite(
                "/native", ("event", TacticConstants.SwitchSlotEvent), ("field", $"Data:{slot - 1}"), ("template", "none")),
            cancellationToken);

        await WaitUntilAsync(tactic => tactic.CurrentSlot == slot - 1, $"The game didn't switch to slot {slot}.", cancellationToken);
    }

    // The creator's screen needn't be open: each choice is its binding, and each step its button's event.
    public async Task CreateTacticAsync(int slot, string style, ByPhase<string> formation, CancellationToken cancellationToken = default)
    {
        var names = await vocabulary.KeysAsync(cancellationToken);
        var styleId = IdOf(names.Styles, style, "style");
        var withBall = IdOf(names.Formations, formation.InPossession ?? string.Empty, "formation");
        var withoutBall = IdOf(names.Formations, formation.OutOfPossession ?? string.Empty, "formation");

        await RewindCreatorAsync(cancellationToken);

        await ChooseAsync(OnTacticForWrite(), TacticConstants.CreatorStyle, styleId, style, cancellationToken);
        await StepCreatorAsync(TacticConstants.CreatorNextEvent, toStage: 1, cancellationToken);

        await ChooseAsync(OnTacticForWrite().Context(TacticConstants.InPossession, true),
            TacticConstants.CreatorFormation, withBall, formation.InPossession, cancellationToken);
        await StepCreatorAsync(TacticConstants.CreatorNextEvent, toStage: 2, cancellationToken);

        await ChooseAsync(OnTacticForWrite().Context(TacticConstants.InPossession, false),
            TacticConstants.CreatorFormation, withoutBall, formation.OutOfPossession, cancellationToken);
        await SendCreatorEventAsync(TacticConstants.CreatorConfirmEvent, cancellationToken);

        await WaitUntilAsync(
            tactic => tactic.CurrentSlot == slot - 1 && HoldsTactic(tactic, slot), $"The game didn't create a tactic in slot {slot}.",
            cancellationToken);
    }

    // A creator left halfway, by the user or by an attempt that failed, goes back to its first step.
    private async Task RewindCreatorAsync(CancellationToken cancellationToken)
    {
        while (await CreatorAsync(cancellationToken) is { CreatorStage: > 0 and var stage })
        {
            await StepCreatorAsync(TacticConstants.CreatorBackEvent, stage - 1, cancellationToken);
        }
    }

    private async Task ChooseAsync(BridgeQuery target, string path, long id, string? key, CancellationToken cancellationToken)
    {
        var result = await SetAsync(target, path, Format(id), cancellationToken);

        if (ValueOf(result.After) != (ulong)id)
        {
            throw new GameRejectedException($"The game's tactic creator didn't take '{key}'.");
        }
    }

    private async Task StepCreatorAsync(string buttonEvent, int toStage, CancellationToken cancellationToken)
    {
        await SendCreatorEventAsync(buttonEvent, cancellationToken);
        await WaitUntilAsync(
            tactic => tactic.CreatorStage == toStage, $"The game's tactic creator didn't move to its step {toStage + 1}.", cancellationToken);
    }

    private Task SendCreatorEventAsync(string buttonEvent, CancellationToken cancellationToken)
    {
        return bridge.WriteAsync<JsonElement>(
            OnTacticForWrite().ToWrite("/native", ("event", buttonEvent), ("data", "null"), ("template", "none")), cancellationToken);
    }

    private async Task WaitUntilAsync(Func<BridgeTacticSettingsDto, bool> done, string failure, CancellationToken cancellationToken)
    {
        var deadline = DateTime.UtcNow + EventTimeout;

        while (!done(await CreatorAsync(cancellationToken)))
        {
            if (DateTime.UtcNow > deadline)
            {
                throw new GameRejectedException(failure);
            }

            await Task.Delay(EventPoll, cancellationToken);
        }
    }

    // The slots, and where the tactic creator stands.
    private Task<BridgeTacticSettingsDto> CreatorAsync(CancellationToken cancellationToken)
    {
        return ValuesAsync<BridgeTacticSettingsDto>(
            OnTactic().Props([
                TacticConstants.CurrentSlot, TacticConstants.Slot1Valid, TacticConstants.Slot2Valid, TacticConstants.Slot3Valid,
                TacticConstants.CreatorStage
            ]),
            cancellationToken);
    }

    private static bool HoldsTactic(BridgeTacticSettingsDto tactic, int slot)
    {
        bool?[] valid = [tactic.Slot1Valid, tactic.Slot2Valid, tactic.Slot3Valid];
        return valid[slot - 1] == true;
    }

    public async Task<WriteOutcome> SetStyleAsync(string style, CancellationToken cancellationToken = default)
    {
        var names = (await vocabulary.KeysAsync(cancellationToken)).Styles;
        var id = IdOf(names, style, "style");

        return Outcome(await SetAsync(OnTacticForWrite(), TacticConstants.Style,
            $"@{TacticConstants.StyleOptions}[PropertyValue={id}]", cancellationToken), names);
    }

    public async Task<WriteOutcome> SetMentalityAsync(string mentality, CancellationToken cancellationToken = default)
    {
        var names = (await vocabulary.KeysAsync(cancellationToken)).Mentalities;
        var id = IdOf(names, mentality, "mentality");

        return Outcome(await SetAsync(OnTacticForWrite(), TacticConstants.MentalityDropdown,
            $"@{TacticConstants.MentalityOptions}[PropertyValue={id}]", cancellationToken), names);
    }

    public async Task<WriteOutcome> SetTeamInstructionAsync(string instruction, string option, CancellationToken cancellationToken = default)
    {
        var entry = (await vocabulary.TeamInstructionsAsync(cancellationToken)).FirstOrDefault(i => i.Instruction == instruction)
            ?? throw new GameRejectedException($"The game has no team instruction '{instruction}'.");
        var choice = entry.Options.FirstOrDefault(o => o.Option == option)?.Id
            ?? throw new GameRejectedException($"{instruction} has no option '{option}'.");

        var result = await SetAsync(
            OnTacticForWrite().Context(TacticConstants.TeamInstructionId, entry.TeamInstructionId ?? -1),
            TacticConstants.SelectedTeamInstruction, Format(choice), cancellationToken);

        return new WriteOutcome(
            TeamInstructionReader.OptionKey(entry, ValueOf(result.Before)), TeamInstructionReader.OptionKey(entry, ValueOf(result.After)));
    }

    public async Task<WriteOutcome> SetFormationAsync(bool inPossession, string formation, CancellationToken cancellationToken = default)
    {
        var names = (await vocabulary.KeysAsync(cancellationToken)).Formations;
        var id = IdOf(names, formation, "formation");

        return Outcome(await SetAsync(OnTacticForWrite().Context(TacticConstants.InPossession, inPossession),
            TacticConstants.Formation, Format(id), cancellationToken), names);
    }

    public async Task MoveAsync(int index, bool inPossession, TacticalPosition position, CancellationToken cancellationToken = default)
    {
        await bridge.WriteAsync<JsonElement>(
            BridgeQuery.Write("/move",
            [
                ("index", Format(index)), ("to", Format(PositionMasks.Of(position))), ("inPossession", inPossession ? "true" : "false")
            ]),
            cancellationToken);
    }

    public async Task PickAsync(int index, int playerId, CancellationToken cancellationToken = default)
    {
        // The plugin names a player by their place in the game's database, and its /pick finds the first team's.
        var picked = await PlayerAsync(playerId, cancellationToken);
        var player = picked.DatabaseIndex ?? throw new GameRejectedException($"The game holds no record of player {playerId}.");

        var isFirstTeam = picked.TeamPath == TacticConstants.TeamPath;

        if (index < LineupSize && isFirstTeam)
        {
            await bridge.WriteAsync<JsonElement>(
                BridgeQuery.Write("/pick", [("index", Format(index)), ("player", Format(player))]),
                cancellationToken);
            return;
        }

        // A bench place, or a player of another of the club's teams, whom the game takes without moving them to the first
        // team: the record the plugin's /pick builds, sent through /native on the user's tactic from the player's team,
        // with the player as that team lists them and where they stand in the matchday squad now.
        var from = (await SelectionAsync(cancellationToken)).FirstOrDefault(place => place.Player?.Index == player)?.Index
                   ?? TacticConstants.OutsideMatchdaySquad;

        var data = JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["PropertyValue"] = TacticConstants.PickPlayerOption,
            ["DisplayValue"] = new Dictionary<string, object>
            {
                ["player"] = $"@{TacticConstants.PlayersFromTeam}[{Format(picked.ListIndex)}]",
                ["PlayerTeamSelectionIndex"] = from,
                ["Index"] = player,
                ["StarRange"] = new Dictionary<string, object> { ["MaxValue"] = 0, ["MinValue"] = 0, ["IsScoutsOpinion"] = false },
                ["TeamSelectionIndex"] = index
            }
        });

        await bridge.WriteAsync<JsonElement>(
            BridgeQuery.FromHuman()
                .Base(picked.TeamPath)
                .Context(TacticConstants.TacticFlag, true)
                .ToWrite("/native",
                    ("event", TacticConstants.PickPlayerEvent),
                    ("field", $"Target:@{(isFirstTeam ? TacticConstants.TacticFromTeam : TacticConstants.TacticFromClubTeam)}"),
                    ("data", data),
                    ("template", "none")),
            cancellationToken);
    }

    // The matchday squad's places: the bench's, then the eleven's.
    private async Task<List<BridgeSelectionPlaceDto>> SelectionAsync(CancellationToken cancellationToken)
    {
        var selection = await ValuesAsync<BridgeSelectionDto>(
            OnTactic()
                .Context(TacticConstants.InPossession, true)
                .Context(TacticConstants.TeamSelectionIndex, 0L)
                .Props([TacticConstants.SelectionDropdown]),
            cancellationToken);

        return (selection.Rows ?? []).Select(row => row.RowData).OfType<BridgeSelectionPlaceDto>().ToList();
    }

    public async Task<WriteOutcome> SetRoleAsync(int index, bool inPossession, string role, CancellationToken cancellationToken = default)
    {
        var names = (await vocabulary.KeysAsync(cancellationToken)).Roles(inPossession);
        var mask = TacticKeys.IdOf(names, role) ?? throw new GameRejectedException($"The game has no role '{role}'.");

        // The role card's own binding; masks are unsigned, and out-of-possession ones need all 64 bits.
        var result = await SetAsync(
            OnTacticForWrite()
                .Context(TacticConstants.InPossession, inPossession)
                .Context(TacticConstants.TeamSelectionIndex, index),
            TacticConstants.PositionRole, $"u:{Format(mask)}", cancellationToken);

        return new WriteOutcome(Key(names, ValueOf(result.Before)), Key(names, ValueOf(result.After)));
    }

    public async Task<WriteOutcome> SetPlayerInstructionAsync(
        int index, bool inPossession, string group, string option, CancellationToken cancellationToken = default)
    {
        var entry = (await vocabulary.PlayerInstructionsAsync(cancellationToken)).FirstOrDefault(g => g.Group == group)
            ?? throw new GameRejectedException($"The game has no player instruction group '{group}'.");
        var choice = option == PlayerInstructionReader.NoInstruction
            ? 0UL
            : entry.Options.FirstOrDefault(o => o.Option is not null && TacticKeys.PlayerInstructionKey(o.Option) == option)?.Id
              ?? throw new GameRejectedException($"{group} has no instruction '{option}'.");

        var result = await SetAsync(
            OnTacticForWrite()
                .Context(TacticConstants.InPossession, inPossession)
                .Context(TacticConstants.TeamSelectionIndex, index)
                .Context(TacticConstants.PlayerInstructionGroupId, entry.GroupId ?? -1),
            TacticConstants.SelectedPlayerInstruction, Format(choice), cancellationToken);

        return new WriteOutcome(
            PlayerInstructionReader.OptionKey(entry, ValueOf(result.Before)),
            PlayerInstructionReader.OptionKey(entry, ValueOf(result.After)));
    }

    private static BridgeQuery OnTactic()
    {
        return BridgeQuery.OnActiveTactic();
    }

    private static BridgeQuery OnTacticForWrite()
    {
        return BridgeQuery.OnActiveTactic(forWrite: true);
    }

    private Task<BridgeWriteResultDto> SetAsync(BridgeQuery target, string path, string value, CancellationToken cancellationToken)
    {
        return bridge.WriteAsync<BridgeWriteResultDto>(target.ToWrite("/set", ("path", path), ("value", value)), cancellationToken);
    }

    private async Task<BridgeTacticSettingsDto> SettingsAsync(CancellationToken cancellationToken)
    {
        var settings = await bridge.GetRecordAsync<BridgeTacticSettingsDto>(
            OnTactic().Props([
                TacticConstants.CurrentSlot, TacticConstants.Slot1Valid, TacticConstants.Slot2Valid, TacticConstants.Slot3Valid,
                TacticConstants.Style, TacticConstants.StyleOptions, TacticConstants.MentalityValue, TacticConstants.MentalityOptions
            ]),
            cancellationToken);

        return settings.Values;
    }

    private Task<BridgeFormationChoiceDto> FormationChoiceAsync(bool inPossession, CancellationToken cancellationToken)
    {
        return ValuesAsync<BridgeFormationChoiceDto>(
            OnTactic()
                .Context(TacticConstants.InPossession, inPossession)
                .Props([TacticConstants.Formation, TacticConstants.FormationOptions]),
            cancellationToken);
    }

    private async Task<long?> FormationAsync(bool inPossession, CancellationToken cancellationToken)
    {
        var formation = await ValuesAsync<BridgeFormationChoiceDto>(
            OnTactic().Context(TacticConstants.InPossession, inPossession).Props([TacticConstants.Formation]),
            cancellationToken);

        return formation.Formation;
    }

    private Task<BridgeListDto<BridgeLineupSlotDto>> LineupAsync(bool inPossession, CancellationToken cancellationToken)
    {
        return bridge.GetListAsync<BridgeLineupSlotDto>(
            OnTactic()
                .Context(TacticConstants.InPossession, inPossession)
                .Each(TacticConstants.TeamSelectionIndex, 0, LineupSize - 1)
                .Props([
                    TacticConstants.LineupPlayerId, TacticConstants.LineupPlayerName, TacticConstants.PositionValue,
                    TacticConstants.RoleValue
                ]),
            cancellationToken);
    }

    private async Task<PickablePlayer> PlayerAsync(int playerId, CancellationToken cancellationToken)
    {
        return (await SquadAsync(cancellationToken)).FirstOrDefault(player => player.Id == playerId)
            ?? throw new GameRejectedException($"No player of the club has id {playerId}.");
    }

    // The first team, then the club's other teams, read once per request.
    private Task<List<PickablePlayer>> SquadAsync(CancellationToken cancellationToken)
    {
        return _squad ??= ReadSquadAsync(cancellationToken);
    }

    private async Task<List<PickablePlayer>> ReadSquadAsync(CancellationToken cancellationToken)
    {
        var clubTeams = await ClubTeams.ReadAsync(bridge, cancellationToken);

        // The other teams' players reach the tactic through the club's first team: only when that's the team the user has.
        var others = clubTeams is [{ IsUsersTeam: true }, ..]
            ? clubTeams.Skip(1).Select(team => TacticConstants.ClubTeamPath(team.Index))
            : [];

        var teams = await Task.WhenAll(others.Prepend(TacticConstants.TeamPath).Select(team => PlayersAsync(team, cancellationToken)));
        return teams.SelectMany(players => players).ToList();
    }

    private async Task<List<PickablePlayer>> PlayersAsync(string teamPath, CancellationToken cancellationToken)
    {
        var players = await bridge.GetListAsync<BridgeRoleFitPlayerDto>(
            BridgeQuery.FromHuman().List($"{teamPath}.{TacticConstants.PlayersFromTeam}").Props([GameConstants.UniqueId, GameConstants.Name, GameConstants.ClubId]),
            cancellationToken);

        return players.Items
            .Select((player, index) => (player, index))
            .Where(row => row.player.Values.Id is not null)
            .Select(row => new PickablePlayer(
                teamPath, row.index, row.player.Source?.Index, row.player.Values.Id!.Value, row.player.Values.Name ?? string.Empty, row.player.Values.ClubId))
            .ToList();
    }

    private async Task<TValues> ValuesAsync<TValues>(BridgeQuery query, CancellationToken cancellationToken) where TValues : new()
    {
        return (await bridge.GetRecordAsync<TValues>(query, cancellationToken)).Values;
    }

    private static EditableSlot Slot(int index, BridgeLineupSlotDto withBall, BridgeLineupSlotDto withoutBall, TacticKeys names)
    {
        return new EditableSlot
        {
            Index = index,
            PlayerId = withBall.PlayerId,
            PlayerName = withBall.PlayerName,
            Position = new ByPhase<TacticalPosition>
            {
                InPossession = withBall.Position is { } mask ? PositionMasks.ToPosition(mask) : null,
                OutOfPossession = withoutBall.Position is { } maskOut ? PositionMasks.ToPosition(maskOut) : null
            },
            Role = new ByPhase<string>
            {
                InPossession = Key(names.InPossessionRoles, withBall.Role),
                OutOfPossession = Key(names.OutOfPossessionRoles, withoutBall.Role)
            }
        };
    }

    // The formations themselves: the groups' entries and the recommendations, not the group headers or the card link
    // (both wrapped in RowData).
    private static IEnumerable<BridgeOptionDto> Leaves(IEnumerable<BridgeOptionDto>? rows)
    {
        return (rows ?? []).SelectMany(row => row.ChildList is { } children ? Leaves(children)
            : row.RowData is null ? [row]
            : []);
    }

    private static long IdOf(IReadOnlyDictionary<long, string> names, string key, string what)
    {
        return TacticKeys.IdOf(names, key) ?? throw new GameRejectedException($"The game has no {what} '{key}'.");
    }

    private static string Format(long value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }

    private static string Format(ulong value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }
}
