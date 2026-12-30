using System.Globalization;
using FluentResults;
using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Application.ResultErrors;
using FootballManager.Domain.Tactics;
using FootballManager.Domain.Tactics.Editing;

namespace FootballManager.Application.Services;

public interface ITacticEditingService
{
    Task<Result<TacticOptions>> GetOptionsAsync(CancellationToken cancellationToken = default);

    /// <summary>Checks and plans the changes; writes them to the game only when <paramref name="apply"/> is set.</summary>
    Task<Result<TacticEdit>> SetTacticAsync(TacticChanges changes, bool apply, CancellationToken cancellationToken = default);
}

// Edits a tactic slot the way a user would in the game, in the game's order: switch to the slot, or create its tactic
// when it's empty (from a style and both formations, as the game's tactic creator asks for), then style (which
// resets the mentality and team instructions), mentality, team instructions, formations (which redo the lineup), and
// last the lineup: picks, position moves, roles, player instructions, marking targets. Each stage plans from what the game holds after
// the one before, so a dry run can only plan what it can see. The first failed write stops the edit.
public class TacticEditingService(ITacticEditorGameClient game) : ITacticEditingService
{
    public const int SlotCount = 3;
    public const int LineupSize = 11;

    /// <summary>The option of a player instruction group that leaves it unset.</summary>
    public const string NoInstruction = "None";

    private static readonly bool[] Phases = [true, false];

    public async Task<Result<TacticOptions>> GetOptionsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return Result.Ok(await game.GetOptionsAsync(cancellationToken));
        }
        catch (GameUnavailableException exception)
        {
            return Result.Fail<TacticOptions>(new GameUnavailableError(exception.Message));
        }
    }

    public async Task<Result<TacticEdit>> SetTacticAsync(
        TacticChanges changes, bool apply, CancellationToken cancellationToken = default)
    {
        try
        {
            var options = await game.GetOptionsAsync(cancellationToken);
            var tactic = await game.GetTacticAsync(cancellationToken);
            var roles = new RoleLookup(game, cancellationToken);
            var errors = Validate(changes, options, tactic);

            if (errors.Count == 0)
            {
                errors.AddRange(await ValidateRolesAsync(changes, tactic, roles));
            }

            if (errors.Count > 0)
            {
                return Result.Fail<TacticEdit>(errors);
            }

            var edit = new TacticEdit { Slot = changes.Slot, Applied = apply };

            try
            {
                await new EditRun(game, options, roles, edit, apply, cancellationToken).RunAsync(changes, tactic);
            }
            catch (GameUnavailableException exception) when (edit.Steps.Any(step => step.Status == EditStepStatus.Done))
            {
                // Some writes went through before a read between them failed: say which, rather than lose them behind
                // the error.
                edit.Notes.Add($"The game stopped answering partway ({exception.Message}). The steps marked Done were " +
                               "applied, the others weren't: check get_tactics before trying again.");
            }

            return Result.Ok(edit);
        }
        catch (GameUnavailableException exception)
        {
            return Result.Fail<TacticEdit>(new GameUnavailableError(exception.Message));
        }
    }

    private static List<IError> Validate(TacticChanges changes, TacticOptions options, EditableTactic tactic)
    {
        var errors = new List<IError>();

        void Add(string property, string message)
        {
            errors.Add(new ValidationError(property, [message]));
        }

        void Check(string property, string? key, IEnumerable<TacticOption> choices)
        {
            var keys = choices.Select(choice => choice.Key).ToList();

            if (key is not null && !keys.Contains(key))
            {
                Add(property, $"Unknown key '{key}'. Use one of: {string.Join(", ", keys)}.");
            }
        }

        if (changes.Slot is < 1 or > SlotCount)
        {
            Add("slot", $"Must be 1 to {SlotCount}.");
        }
        else if (!tactic.Slots.Contains(changes.Slot))
        {
            ValidateNewTactic(changes, tactic, Add);
        }

        Check("style", changes.Style, options.Styles);
        Check("mentality", changes.Mentality, options.Mentalities);

        foreach (var (key, option) in changes.TeamInstructions)
        {
            var instruction = options.TeamInstructions.FirstOrDefault(i => i.Key == key);

            if (instruction is null)
            {
                Add($"teamInstructions.{key}",
                    $"Unknown team instruction. Use one of: {string.Join(", ", options.TeamInstructions.Select(i => i.Key))}.");
            }
            else
            {
                Check($"teamInstructions.{key}", option, instruction.Options);
            }
        }

        foreach (var inPossession in Phases)
        {
            Check($"formation.{PhaseProperty(inPossession)}", changes.Formation?.For(inPossession), options.Formations.For(inPossession) ?? []);
        }

        ValidateLineup(changes.Lineup, options, tactic, Add);
        ValidateBench(changes, tactic, Add);
        return errors;
    }

    // The game's tactic creator needs a style and both formations, and puts the tactic in the first empty slot.
    private static void ValidateNewTactic(TacticChanges changes, EditableTactic tactic, Action<string, string> add)
    {
        var firstEmpty = Enumerable.Range(1, SlotCount).First(slot => !tactic.Slots.Contains(slot));

        if (changes.Slot != firstEmpty)
        {
            add("slot", $"Slot {changes.Slot} holds no tactic, and the game creates a new one in the first empty slot: use slot {firstEmpty}.");
            return;
        }

        if (changes.Style is null)
        {
            add("style", $"Slot {changes.Slot} holds no tactic: give the style to create one with (BlankSlate starts from nothing).");
        }

        foreach (var inPossession in Phases.Where(phase => changes.Formation?.For(phase) is null))
        {
            add($"formation.{PhaseProperty(inPossession)}",
                $"Slot {changes.Slot} holds no tactic: give the formation {PhaseName(inPossession)} to create one with.");
        }
    }

    private static void ValidateBench(TacticChanges changes, EditableTactic tactic, Action<string, string> add)
    {
        if (changes.Bench is not { } bench)
        {
            return;
        }

        // Before the team's first tactic the game lists no places: the bench is checked once the tactic is there.
        if (bench.Count > tactic.Bench.Count && tactic.Slots.Count > 0)
        {
            add("bench", $"The bench has {tactic.Bench.Count} places, not {bench.Count}.");
        }

        foreach (var duplicate in bench.GroupBy(id => id).Where(group => group.Count() > 1))
        {
            add("bench", $"Player {duplicate.Key} is listed {duplicate.Count()} times.");
        }

        // The eleven once the lineup is placed: all eleven when given, else the current one.
        var starters = changes.Lineup.Count == LineupSize
            ? changes.Lineup.Select(change => change.PlayerId).ToHashSet()
            : tactic.Lineup.Select(slot => slot.PlayerId).OfType<int>().ToHashSet();

        for (var i = 0; i < bench.Count; i++)
        {
            if (!tactic.Squad.ContainsKey(bench[i]))
            {
                add($"bench[{i}]", $"No first-team player has id {bench[i]} (get_squad lists their ids).");
            }
            else if (starters.Contains(bench[i]))
            {
                add($"bench[{i}]", $"{Name(tactic, bench[i])} starts: a starter can't be on the bench too.");
            }
        }
    }

    private static void ValidateLineup(
        List<LineupChange> lineup, TacticOptions options, EditableTactic tactic, Action<string, string> add)
    {
        if (lineup.Count > LineupSize)
        {
            add("lineup", $"A lineup has {LineupSize} players, not {lineup.Count}.");
            return;
        }

        foreach (var duplicate in lineup.GroupBy(change => change.PlayerId).Where(group => group.Count() > 1))
        {
            add("lineup", $"Player {duplicate.Key} is listed {duplicate.Count()} times.");
        }

        var starters = tactic.Lineup.Select(slot => slot.PlayerId).OfType<int>().ToHashSet();
        var newcomers = lineup.Where(change => !starters.Contains(change.PlayerId)).ToList();

        if (newcomers.Count > 0 && lineup.Count < LineupSize)
        {
            add("lineup", $"{string.Join(", ", newcomers.Select(change => Name(tactic, change.PlayerId)))} " +
                          $"{(newcomers.Count == 1 ? "isn't" : "aren't")} in the starting eleven: to bring players in, list all {LineupSize}.");
        }

        for (var i = 0; i < lineup.Count; i++)
        {
            var change = lineup[i];
            var property = $"lineup[{i}]";

            if (!tactic.Squad.ContainsKey(change.PlayerId))
            {
                add($"{property}.playerId", $"No first-team player has id {change.PlayerId} (get_squad lists their ids).");
            }

            foreach (var inPossession in Phases)
            {
                var phase = PhaseProperty(inPossession);
                var code = change.Position?.For(inPossession);

                if (code is not null && !TacticalPosition.TryParse(code, out _))
                {
                    add($"{property}.position.{phase}", $"Unknown position '{code}'. Use FM's codes: GK, DR, DCL, DC, DCR, DL, WBR, DMR, DM, MR, MC, AMCL, ST, ...");
                }
                else if (code is null && newcomers.Contains(change))
                {
                    add($"{property}.position.{phase}", $"{Name(tactic, change.PlayerId)} comes into the eleven: give their position in both phases.");
                }

                if (change.Role?.For(inPossession) is { } role && !(options.Roles.For(inPossession) ?? []).Contains(role))
                {
                    add($"{property}.role.{phase}", $"Unknown {PhaseName(inPossession)} role '{role}'. The position's roles are listed by get_role_fit.");
                }

                ValidateInstructions(change.Instructions?.For(inPossession), options, inPossession, $"{property}.instructions.{phase}", add);
            }

            ValidateMarkingTarget(change, $"{property}.markingTarget", add);
        }

        foreach (var inPossession in Phases)
        {
            var positions = lineup
                .Select(change => change.Position?.For(inPossession))
                .Select(code => TacticalPosition.TryParse(code, out var position) ? position : null)
                .OfType<TacticalPosition>()
                .ToList();

            foreach (var shared in positions.GroupBy(position => position).Where(group => group.Count() > 1))
            {
                add("lineup", $"{shared.Count()} players are given {shared.Key.Code} {PhaseName(inPossession)}.");
            }

            if (positions.Count(position => position.Position == PitchPosition.GK) > 1)
            {
                add("lineup", $"Only one player can be GK {PhaseName(inPossession)}.");
            }
        }
    }

    private static void ValidateInstructions(
        List<string>? keys, TacticOptions options, bool inPossession, string property, Action<string, string> add)
    {
        if (keys is null)
        {
            return;
        }

        var groups = options.PlayerInstructions.Where(group => group.InPossession == inPossession).ToList();
        var chosen = new List<string>();

        foreach (var key in keys)
        {
            var group = groups.FirstOrDefault(g => g.Options.Any(option => option.Key == key));

            if (group is null)
            {
                add(property, $"Unknown {PhaseName(inPossession)} player instruction '{key}'. get_tactic_options lists them by group.");
            }
            else if (chosen.Contains(group.Key))
            {
                add(property, $"Only one instruction per group: {group.Key} is given twice.");
            }
            else
            {
                chosen.Add(group.Key);
            }
        }
    }

    // Without a list of instructions the slot keeps the one it holds, which is only known when the target is planned.
    private static void ValidateMarkingTarget(LineupChange change, string property, Action<string, string> add)
    {
        if (change.MarkingTarget is not { } target || change.Instructions?.OutOfPossession is not { } keys)
        {
            return;
        }

        var instruction = keys.FirstOrDefault(MarkingInstructions.NeedsTarget);

        if (instruction is null)
        {
            add(property, $"A marking target needs {MarkingInstructions.Position} or {MarkingInstructions.Player} among the " +
                          "out of possession instructions.");
        }
        else if (instruction == MarkingInstructions.Position && !TacticalPosition.TryParse(target, out _))
        {
            add(property, $"Unknown position '{target}'. Use FM's codes: DM, AMC, WBL, STR, ...");
        }
    }

    // Roles depend on the position: checked against the game's own list wherever the position is known before writing.
    private static async Task<List<IError>> ValidateRolesAsync(TacticChanges changes, EditableTactic tactic, RoleLookup roles)
    {
        var errors = new List<IError>();

        // Switching slot or formation changes the positions the players have now.
        var positionsHold = changes.Slot == tactic.ActiveSlot && changes.Formation?.InPossession is null && changes.Formation?.OutOfPossession is null;

        for (var i = 0; i < changes.Lineup.Count; i++)
        {
            var change = changes.Lineup[i];
            var slot = tactic.Lineup.FirstOrDefault(s => s.PlayerId == change.PlayerId);

            foreach (var inPossession in Phases)
            {
                if (change.Role?.For(inPossession) is not { } role)
                {
                    continue;
                }

                var position = TacticalPosition.TryParse(change.Position?.For(inPossession), out var given) ? given
                    : positionsHold ? slot?.Position.For(inPossession)
                    : null;

                if (position is not null && await roles.CheckAsync(change.PlayerId, position, inPossession, role) is { } problem)
                {
                    errors.Add(new ValidationError($"lineup[{i}].role.{PhaseProperty(inPossession)}", [problem]));
                }
            }
        }

        return errors;
    }

    private static string Name(EditableTactic tactic, int playerId)
    {
        return tactic.Squad.GetValueOrDefault(playerId) ?? $"Player {playerId}";
    }

    private static string PhaseProperty(bool inPossession)
    {
        return inPossession ? "inPossession" : "outOfPossession";
    }

    private static string PhaseName(bool inPossession)
    {
        return inPossession ? "in possession" : "out of possession";
    }

    // The roles a position offers a player, asked once per player, position and phase.
    private sealed class RoleLookup(ITacticEditorGameClient game, CancellationToken cancellationToken)
    {
        private readonly Dictionary<(int, PitchPosition, bool), List<RoleRating>> _roles = [];

        public async Task<List<RoleRating>> GetAsync(int playerId, TacticalPosition position, bool inPossession)
        {
            var key = (playerId, position.Position, inPossession);

            if (!_roles.TryGetValue(key, out var roles))
            {
                roles = await game.GetRolesAsync(playerId, position.Position, inPossession, cancellationToken);
                _roles[key] = roles;
            }

            return roles;
        }

        /// <summary>Null when the position offers the role, else why not.</summary>
        public async Task<string?> CheckAsync(int playerId, TacticalPosition position, bool inPossession, string role)
        {
            var roles = await GetAsync(playerId, position, inPossession);

            if (roles.Any(r => r.Key == role))
            {
                return null;
            }

            return roles.Count == 0
                ? $"The game rates player {playerId} in no {PhaseName(inPossession)} role at {position.Code}."
                : $"{position.Code} has no {PhaseName(inPossession)} role '{role}'. It offers: {string.Join(", ", roles.Select(r => r.Key))}.";
        }

        public async Task<string?> RatingAsync(int playerId, TacticalPosition position, bool inPossession, string role)
        {
            var rating = (await GetAsync(playerId, position, inPossession)).FirstOrDefault(r => r.Key == role)?.Rating;
            return rating is null ? null : $"rated {rating.Display}";
        }
    }

    private sealed class EditRun(
        ITacticEditorGameClient game, TacticOptions options, RoleLookup roles, TacticEdit edit, bool apply,
        CancellationToken cancellationToken) : StepRun(edit.Steps, apply)
    {
        public async Task RunAsync(TacticChanges changes, EditableTactic tactic)
        {
            // What a dry run can't see before writing: another slot's settings, and positions after a formation change.
            var settingsUnseen = false;
            var lineupUnseen = false;

            var creating = !tactic.Slots.Contains(changes.Slot);

            if (creating)
            {
                await CreateAsync(changes);

                // Without the tactic there's nothing for the rest to go into.
                if (Stopped)
                {
                    return;
                }

                tactic = await RefreshAsync(tactic);
                settingsUnseen = lineupUnseen = !Apply;
            }
            else if (changes.Slot != tactic.ActiveSlot)
            {
                await WriteAsync(Step("Switch slot", null, $"slot {tactic.ActiveSlot}", $"slot {changes.Slot}"), async () =>
                {
                    await game.SwitchSlotAsync(changes.Slot, cancellationToken);
                    return null;
                });

                edit.Notes.Add($"Slot {changes.Slot} becomes the tactic the team plays, and stays so. The starting eleven " +
                               "goes with it by slot index, as when switching in the game.");
                tactic = await RefreshAsync(tactic);
                settingsUnseen = lineupUnseen = !Apply;
            }

            // A setting asked for that the tactic already holds gets an Unchanged step, so the answer accounts for every
            // one; only what a dry run can see can be found unchanged.
            bool Holds(string? current, string asked) => !settingsUnseen && current == asked;

            // A new tactic is created with its style and formations.
            if (!creating && changes.Style is { } style)
            {
                if (Holds(tactic.Style, style))
                {
                    Unchanged(Step("Style", null, style, style));
                }
                else
                {
                    await WriteAsync(Step("Style", null, settingsUnseen ? null : tactic.Style, style),
                        async () => (await game.SetStyleAsync(style, cancellationToken)).After);

                    edit.Notes.Add("A new style resets the mentality and every team instruction to the style's own; the " +
                                   "ones given here are set after it.");
                    tactic = await RefreshAsync(tactic);
                    settingsUnseen |= !Apply;
                }
            }

            if (changes.Mentality is { } mentality)
            {
                if (Holds(tactic.Mentality, mentality))
                {
                    Unchanged(Step("Mentality", null, mentality, mentality));
                }
                else
                {
                    await WriteAsync(Step("Mentality", null, settingsUnseen ? null : tactic.Mentality, mentality),
                        async () => (await game.SetMentalityAsync(mentality, cancellationToken)).After);
                }
            }

            var instructions = changes.TeamInstructions
                .Select(change => (Instruction: change.Key, Option: change.Value, Current: tactic.TeamInstructions.GetValueOrDefault(change.Key)))
                .ToList();

            foreach (var (instruction, option, _) in instructions.Where(change => Holds(change.Current, change.Option)))
            {
                Unchanged(Step("Team instruction", instruction, option, option));
            }

            await WriteAllAsync(instructions
                .Where(change => !Holds(change.Current, change.Option))
                .Select(change => Write(
                    Step("Team instruction", change.Instruction, settingsUnseen ? null : change.Current, change.Option),
                    async () => (await game.SetTeamInstructionAsync(change.Instruction, change.Option, cancellationToken)).After))
                .ToList());

            var formationChanged = false;

            foreach (var inPossession in creating ? [] : Phases)
            {
                var current = tactic.Formation.For(inPossession);

                if (changes.Formation?.For(inPossession) is not { } formation)
                {
                    continue;
                }

                if (Holds(current, formation))
                {
                    Unchanged(Step("Formation", PhaseName(inPossession), formation, formation));
                    continue;
                }

                await WriteAsync(Step("Formation", PhaseName(inPossession), settingsUnseen ? null : current, formation),
                    async () => (await game.SetFormationAsync(inPossession, formation, cancellationToken)).After);
                formationChanged = true;
            }

            if (formationChanged)
            {
                edit.Notes.Add("A formation change makes the game redo the lineup: players change slots and that phase's " +
                               "roles go back to their defaults. The lineup given here is placed after it.");
                tactic = await RefreshAsync(tactic);
                lineupUnseen |= !Apply;
            }

            if (changes.Lineup.Count > 0 && lineupUnseen)
            {
                edit.Steps.Add(new TacticEditStep
                {
                    Action = "Lineup",
                    To = $"{changes.Lineup.Count} players",
                    Status = EditStepStatus.Planned,
                    Detail = "Picks, moves, roles and player instructions are planned once the slot and formation are in place."
                });
            }
            else if (changes.Lineup.Count > 0)
            {
                await LineupAsync(changes.Lineup, tactic);
            }
            else if (tactic.Lineup.Count > 0 && tactic.Lineup.All(slot => slot.PlayerId is null))
            {
                edit.Notes.Add($"The starting eleven is empty: name all {LineupSize} with lineup, each with a position in both phases.");
            }

            // Picks into the eleven can move players between it and the bench: the bench is read again after them.
            await BenchAsync(changes.Bench, await RefreshAsync(tactic), lineupUnseen, picksPlanned: !Apply && changes.Lineup.Count > 0);
        }

        private async Task CreateAsync(TacticChanges changes)
        {
            var (style, formation) = (changes.Style!, changes.Formation!);

            await WriteAsync(
                Step("Create tactic", $"slot {changes.Slot}", null, $"{style}, {formation.InPossession} / {formation.OutOfPossession}"),
                async () =>
                {
                    await game.CreateTacticAsync(changes.Slot, style, formation, cancellationToken);
                    return null;
                });

            edit.Notes.Add($"Slot {changes.Slot} was empty: its new tactic becomes the one the team plays, and stays so. It " +
                           "takes the style's own mentality and team instructions; the ones given here are set after it.");
        }

        // Fills the bench's places in order. A pick of a player from elsewhere in the matchday squad swaps him with the
        // place's player, as in the game; one from outside it puts him there and the place's player leaves the squad.
        private async Task BenchAsync(List<int>? bench, EditableTactic tactic, bool lineupUnseen, bool picksPlanned)
        {
            if (bench is null)
            {
                if (tactic.Bench.Count > 0 && tactic.Bench.All(place => place.PlayerId is null))
                {
                    edit.Notes.Add($"The bench is empty: the team would play without substitutes. Name up to {tactic.Bench.Count} with bench.");
                }

                return;
            }

            if (lineupUnseen)
            {
                edit.Steps.Add(new TacticEditStep
                {
                    Action = "Bench",
                    To = $"{bench.Count} players",
                    Status = EditStepStatus.Planned,
                    Detail = "Planned once the lineup is in place."
                });
                return;
            }

            if (bench.Count > tactic.Bench.Count)
            {
                Fail(Step("Bench", null, null, $"{bench.Count} players"), $"The bench has {tactic.Bench.Count} places, not {bench.Count}.");
                return;
            }

            if (picksPlanned)
            {
                edit.Notes.Add("The bench is planned from the matchday squad as it stands: picks into the eleven may move " +
                               "players between it and the bench first.");
            }

            var picks = new List<(TacticEditStep Step, int Index, string? Expected)>();

            for (var i = 0; i < bench.Count; i++)
            {
                var place = tactic.Bench[i];
                var playerId = bench[i];

                if (place.PlayerId == playerId)
                {
                    continue;
                }

                var incoming = tactic.Squad.GetValueOrDefault(playerId);
                var step = Step("Bench", $"place {i + 1}", place.PlayerName ?? "empty", incoming);

                await WriteAsync(step, async () =>
                {
                    await game.PickAsync(place.Index, playerId, cancellationToken);
                    return null;
                });

                picks.Add((step, place.Index, incoming));
            }

            if (picks.Count == 0)
            {
                return;
            }

            tactic = await RefreshAsync(tactic);

            foreach (var (step, index, expected) in picks.Where(p => Apply && p.Step.Status == EditStepStatus.Done))
            {
                var held = tactic.Bench.FirstOrDefault(place => place.Index == index)?.PlayerName;

                if (held != expected)
                {
                    step.Status = EditStepStatus.Failed;
                    step.Detail = $"The game holds {held ?? "nobody"} there instead (a trialist can't be picked, say).";
                    Stopped = true;
                }
            }
        }

        private async Task LineupAsync(List<LineupChange> lineup, EditableTactic tactic)
        {
            var slots = Assign(lineup, tactic);

            // Who each slot is for: a dry run's picks aren't made, so the slots still name the players going out.
            var players = tactic.Lineup.ToDictionary(slot => slot.Index, slot => slot.PlayerName ?? $"slot {slot.Index}");

            foreach (var (playerId, index) in slots)
            {
                players[index] = tactic.Squad.GetValueOrDefault(playerId) ?? players[index];
            }

            var picks = await PickAsync(lineup, tactic, slots);

            if (picks.Count > 0)
            {
                edit.Notes.Add("The starting eleven is the team's selection, shared by every slot: the picks change it " +
                               "whichever tactic is played.");
                tactic = await RefreshAsync(tactic);
                Verify(picks, tactic, slot => slot.PlayerName);
            }

            // Where each slot stands once moved; a dry run plans the roles from it.
            var targets = new Dictionary<bool, Dictionary<int, TacticalPosition>>();
            var moved = new HashSet<(int, bool)>();

            foreach (var inPossession in Phases)
            {
                if (Targets(lineup, tactic, slots, inPossession) is not { } target)
                {
                    return;
                }

                targets[inPossession] = target;
                var moves = await MoveAsync(tactic, inPossession, target, players);
                moved.UnionWith(moves.Select(move => (move.Index, inPossession)));
            }

            if (moved.Count > 0)
            {
                tactic = await RefreshAsync(tactic);
            }

            await RolesAsync(lineup, tactic, slots, targets, moved, players);
            await InstructionsAsync(lineup, slots, players);
            await MarkingTargetsAsync(lineup, slots, players);
        }

        // Players already in the eleven keep their slot; a newcomer takes the slot of one who isn't listed, preferably
        // one already where they're to play (the goalkeeper's for a goalkeeper), so fewer moves follow.
        private static Dictionary<int, int> Assign(List<LineupChange> lineup, EditableTactic tactic)
        {
            var slots = new Dictionary<int, int>();
            var open = new List<EditableSlot>();

            foreach (var slot in tactic.Lineup)
            {
                if (slot.PlayerId is { } id && lineup.Any(change => change.PlayerId == id))
                {
                    slots[id] = slot.Index;
                }
                else
                {
                    open.Add(slot);
                }
            }

            foreach (var change in lineup.Where(change => !slots.ContainsKey(change.PlayerId)))
            {
                TacticalPosition.TryParse(change.Position?.InPossession, out var wanted);
                var goalkeeper = wanted?.Position == PitchPosition.GK;

                var slot = open.FirstOrDefault(s => s.Position.InPossession == wanted)
                    ?? open.FirstOrDefault(s => (s.Position.InPossession?.Position == PitchPosition.GK) == goalkeeper)
                    ?? open[0];

                open.Remove(slot);
                slots[change.PlayerId] = slot.Index;
            }

            return slots;
        }

        private async Task<List<(TacticEditStep Step, int Index, string? Expected)>> PickAsync(
            List<LineupChange> lineup, EditableTactic tactic, Dictionary<int, int> slots)
        {
            var picks = new List<(TacticEditStep, int, string?)>();

            // One at a time: each moves a player between the eleven and the bench.
            foreach (var change in lineup)
            {
                var index = slots[change.PlayerId];
                var outgoing = tactic.Lineup[index];

                if (outgoing.PlayerId == change.PlayerId)
                {
                    continue;
                }

                var incoming = tactic.Squad.GetValueOrDefault(change.PlayerId);
                var step = Step("Pick", $"slot {index}", outgoing.PlayerName, incoming);

                await WriteAsync(step, async () =>
                {
                    await game.PickAsync(index, change.PlayerId, cancellationToken);
                    return null;
                });

                picks.Add((step, index, incoming));
            }

            return picks;
        }

        // The position of every slot in a phase once the lineup's are applied; null (and a failed step) when the shape
        // isn't one the game can take.
        private Dictionary<int, TacticalPosition>? Targets(
            List<LineupChange> lineup, EditableTactic tactic, Dictionary<int, int> slots, bool inPossession)
        {
            var target = tactic.Lineup
                .Where(slot => slot.Position.For(inPossession) is not null)
                .ToDictionary(slot => slot.Index, slot => slot.Position.For(inPossession)!);

            foreach (var change in lineup)
            {
                if (TacticalPosition.TryParse(change.Position?.For(inPossession), out var position))
                {
                    target[slots[change.PlayerId]] = position!;
                }
            }

            var goalkeeper = tactic.Lineup.FirstOrDefault(slot => slot.Position.For(inPossession)?.Position == PitchPosition.GK);
            var problem = target.Values.Distinct().Count() < target.Count
                    ? $"Two slots would share a position {PhaseName(inPossession)}: give the players whose spots are taken new ones too."
                : goalkeeper is not null && (target.GetValueOrDefault(goalkeeper.Index)?.Position != PitchPosition.GK
                                             || target.Values.Count(p => p.Position == PitchPosition.GK) > 1)
                    ? $"The goalkeeper's slot stays GK {PhaseName(inPossession)}: put the goalkeeper you want there and the others elsewhere."
                : null;

            if (problem is null)
            {
                return target;
            }

            Fail(Step("Positions", PhaseName(inPossession), null, null), problem);
            return null;
        }

        private async Task<List<(int Index, TacticalPosition To)>> MoveAsync(
            EditableTactic tactic, bool inPossession, Dictionary<int, TacticalPosition> target, Dictionary<int, string> players)
        {
            var current = tactic.Lineup
                .Where(slot => slot.Position.For(inPossession) is not null)
                .ToDictionary(slot => slot.Index, slot => slot.Position.For(inPossession)!);
            var moves = PlanMoves(current, target);
            var at = new Dictionary<int, TacticalPosition>(current);

            // One at a time: each needs its spot free.
            foreach (var (index, to) in moves)
            {
                await WriteAsync(Step("Move", $"{players[index]} ({PhaseName(inPossession)})", at[index].Code, to.Code), async () =>
                {
                    await game.MoveAsync(index, inPossession, to, cancellationToken);
                    return null;
                });

                at[index] = to;
            }

            return moves;
        }

        // Moves to free spots first; when every slot left waits on another's spot, one is parked on a spot nobody
        // holds or wants.
        private static List<(int Index, TacticalPosition To)> PlanMoves(
            Dictionary<int, TacticalPosition> current, Dictionary<int, TacticalPosition> target)
        {
            var at = new Dictionary<int, TacticalPosition>(current);
            var moves = new List<(int, TacticalPosition)>();

            while (at.Keys.Where(index => target.ContainsKey(index) && at[index] != target[index]).ToList() is { Count: > 0 } pending)
            {
                var free = pending.Where(index => !at.ContainsValue(target[index])).Select(index => (int?)index).FirstOrDefault();

                if (free is { } index)
                {
                    at[index] = target[index];
                    moves.Add((index, target[index]));
                    continue;
                }

                var spot = TacticalPosition.All.First(position =>
                    position.Position != PitchPosition.GK && !at.ContainsValue(position) && !target.ContainsValue(position));

                at[pending[0]] = spot;
                moves.Add((pending[0], spot));
            }

            return moves;
        }

        private async Task RolesAsync(
            List<LineupChange> lineup, EditableTactic tactic, Dictionary<int, int> slots,
            Dictionary<bool, Dictionary<int, TacticalPosition>> targets, HashSet<(int, bool)> moved, Dictionary<int, string> players)
        {
            var writes = new List<(TacticEditStep, Func<Task<string?>>)>();

            foreach (var change in lineup)
            {
                var slot = tactic.Lineup[slots[change.PlayerId]];

                foreach (var inPossession in Phases)
                {
                    if (change.Role?.For(inPossession) is not { } role)
                    {
                        continue;
                    }

                    // A dry run doesn't move anyone, and a move can reset the role, so it plans every moved slot's role.
                    var position = Apply ? slot.Position.For(inPossession) : targets[inPossession].GetValueOrDefault(slot.Index);
                    var current = slot.Role.For(inPossession);

                    if (position is null)
                    {
                        continue;
                    }

                    var step = Step("Role", $"{players[slot.Index]} ({PhaseName(inPossession)}, {position.Code})", current, role);

                    if (current == role && (Apply || !moved.Contains((slot.Index, inPossession))))
                    {
                        Unchanged(step);
                        continue;
                    }

                    if (await roles.CheckAsync(change.PlayerId, position, inPossession, role) is { } problem)
                    {
                        Fail(step, problem);
                        return;
                    }

                    step.Detail = await roles.RatingAsync(change.PlayerId, position, inPossession, role);
                    writes.Add(Write(step, async () =>
                        (await game.SetRoleAsync(slot.Index, inPossession, role, cancellationToken)).After));
                }
            }

            await WriteAllAsync(writes);
        }

        // A phase's list replaces all of that phase's instructions: a group it doesn't name goes back to none, except
        // the groups the role or position locks (a defensive midfielder always holds position), which keep their option.
        private async Task InstructionsAsync(List<LineupChange> lineup, Dictionary<int, int> slots, Dictionary<int, string> players)
        {
            var writes = new List<(TacticEditStep, Func<Task<string?>>)>();

            foreach (var change in lineup)
            {
                var index = slots[change.PlayerId];

                foreach (var inPossession in Phases)
                {
                    if (change.Instructions?.For(inPossession) is not { } keys)
                    {
                        continue;
                    }

                    // Instructions belong to the slot, not the player: they stay when players change.
                    var current = await game.GetPlayerInstructionsAsync(index, inPossession, cancellationToken);

                    foreach (var group in options.PlayerInstructions.Where(group => group.InPossession == inPossession))
                    {
                        var asked = group.Options.FirstOrDefault(option => keys.Contains(option.Key))?.Key;
                        var setting = current.GetValueOrDefault(group.Key);
                        var held = setting?.Option ?? NoInstruction;
                        var subject = $"{players[index]} ({PhaseName(inPossession)}): {group.Key}";

                        // Only the groups the list names are reported unchanged: clearing the others is implied.
                        if (asked is not null && asked == held)
                        {
                            Unchanged(Step("Player instruction", subject, held, asked),
                                setting?.Locked == true ? "The role or position already sets it." : null);
                            continue;
                        }

                        if (setting?.Locked == true)
                        {
                            if (asked is not null)
                            {
                                Fail(Step("Player instruction", subject, held, asked),
                                    $"The role or position sets {group.Key} to {held}; change the role to change it.");
                                return;
                            }

                            continue;
                        }

                        var wanted = asked ?? NoInstruction;

                        if (wanted == held)
                        {
                            continue;
                        }

                        var step = Step("Player instruction", subject, held, wanted);

                        // Clearing a group the list doesn't name goes back to the role's default, which some roles
                        // set (a channel midfielder moves into channels): that's the reset, not a failure.
                        writes.Add(Write(step, async () =>
                        {
                            var after = (await game.SetPlayerInstructionAsync(index, inPossession, group.Key, wanted, cancellationToken)).After;

                            if (asked is not null || after == NoInstruction)
                            {
                                return after;
                            }

                            step.Detail = $"The role keeps {after}.";
                            return null;
                        }));
                    }
                }
            }

            await WriteAllAsync(writes);
        }

        // Whom to mark goes in once the instruction that needs it is held: only then does the game offer targets.
        private async Task MarkingTargetsAsync(List<LineupChange> lineup, Dictionary<int, int> slots, Dictionary<int, string> players)
        {
            foreach (var change in lineup)
            {
                var index = slots[change.PlayerId];
                var given = change.Instructions?.OutOfPossession;
                var asked = given?.FirstOrDefault(MarkingInstructions.NeedsTarget);

                if (change.MarkingTarget is null && asked is null)
                {
                    continue;
                }

                var subject = $"{players[index]} ({PhaseName(false)})";

                if (Stopped)
                {
                    if (change.MarkingTarget is not null)
                    {
                        await WriteAsync(Step("Marking target", subject, null, change.MarkingTarget), () => Task.FromResult<string?>(null));
                    }

                    continue;
                }

                var targets = await game.GetMarkingTargetsAsync(index, cancellationToken);
                var instruction = asked ?? targets.Instruction;

                // A dry run doesn't set the instruction, so it can't see the targets it will offer.
                var visible = instruction == targets.Instruction;

                if (change.MarkingTarget is not { } wanted)
                {
                    if (!visible || targets.Held is null)
                    {
                        edit.Notes.Add($"{players[index]} gets {instruction} without a target, which may leave nobody to mark: give a " +
                                       "markingTarget, or choose it in the game.");
                    }

                    continue;
                }

                if (!MarkingInstructions.NeedsTarget(instruction))
                {
                    Fail(Step("Marking target", subject, null, wanted),
                        $"The slot holds neither {MarkingInstructions.Position} nor {MarkingInstructions.Player}: give one of them in the " +
                        "out of possession instructions, with the others to keep.");
                    return;
                }

                if (!visible)
                {
                    var step = Step("Marking target", subject, null, TargetCode(instruction, wanted) ?? wanted);
                    step.Detail = "Checked against the game's own list once the instruction is set.";
                    await WriteAsync(step, () => Task.FromResult<string?>(null));
                    continue;
                }

                var matches = Matching(targets.Options, instruction, wanted);

                if (matches.Count != 1)
                {
                    Fail(Step("Marking target", subject, targets.Held?.Name, wanted),
                        $"{(matches.Count == 0 ? "The game doesn't offer that target" : "That fits several targets")}. Use one of: " +
                        $"{string.Join(", ", (matches.Count == 0 ? targets.Options : matches).Select(option => option.Name))}.");
                    return;
                }

                var target = matches[0];

                if (target.Value == targets.Held?.Value)
                {
                    Unchanged(Step("Marking target", subject, target.Name, target.Name));
                    continue;
                }

                await WriteAsync(Step("Marking target", subject, targets.Held?.Name, target.Name), async () =>
                {
                    var after = await game.SetMarkingTargetAsync(index, target, cancellationToken);
                    return after == target.Value ? target.Name : targets.Options.FirstOrDefault(option => option.Value == after)?.Name ?? "no target";
                });
            }
        }

        private static string? TargetCode(string? instruction, string wanted)
        {
            return instruction == MarkingInstructions.Position && TacticalPosition.TryParse(wanted, out var position) ? position!.Code : null;
        }

        // A position by its code; an opponent by his name, whole or in part, as names come from the game's database.
        private static List<MarkingTarget> Matching(List<MarkingTarget> options, string? instruction, string wanted)
        {
            if (instruction == MarkingInstructions.Position)
            {
                var code = TargetCode(instruction, wanted);
                return options.Where(option => option.Name == code).ToList();
            }

            var whole = options.Where(option => option.Name.Equals(wanted.Trim(), StringComparison.OrdinalIgnoreCase)
                || NameOf(option).Equals(wanted.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();

            return whole.Count > 0 || string.IsNullOrWhiteSpace(wanted)
                ? whole
                : options.Where(option => CultureInfo.InvariantCulture.CompareInfo.IndexOf(
                    NameOf(option), wanted.Trim(), CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0).ToList();
        }

        // "Jack Hinshelwood (AM (C))" without the position.
        private static string NameOf(MarkingTarget opponent)
        {
            var position = opponent.Name.IndexOf(" (", StringComparison.Ordinal);
            return position > 0 ? opponent.Name[..position] : opponent.Name;
        }

        // After a refresh, marks the steps whose slot doesn't hold what they wrote.
        private void Verify(
            List<(TacticEditStep Step, int Index, string? Expected)> steps, EditableTactic tactic, Func<EditableSlot, string?> value)
        {
            foreach (var (step, index, expected) in steps.Where(s => Apply && s.Step.Status == EditStepStatus.Done))
            {
                var held = value(tactic.Lineup[index]);

                if (held != expected)
                {
                    step.Status = EditStepStatus.Failed;
                    step.Detail = $"The game holds {held ?? "nothing"} there instead.";
                    Stopped = true;
                }
            }
        }

        private async Task<EditableTactic> RefreshAsync(EditableTactic tactic)
        {
            return Apply && !Stopped ? await game.GetTacticAsync(cancellationToken) : tactic;
        }
    }
}
