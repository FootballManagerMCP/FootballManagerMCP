using System.Text.Json;
using FluentResults;
using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Application.ResultErrors;
using FootballManager.Domain.Tactics;
using FootballManager.Domain.Tactics.Editing;
using FootballManager.Domain.Tactics.Opposition;

namespace FootballManager.Application.Services;

public interface ITacticKeeper
{
    /// <summary>
    /// Everything the active tactic and the opposition instructions hold. Throws
    /// <see cref="GameUnavailableException"/> when the game doesn't give all of it: a part missing couldn't be put back.
    /// </summary>
    Task<KeptTactic> ReadAsync(CancellationToken cancellationToken = default);

    /// <summary>Sets again what changed since <paramref name="kept"/> was read. Returns what to tell the user about it.</summary>
    Task<List<string>> PutBackAsync(KeptTactic kept, CancellationToken cancellationToken = default);
}

// A set piece change makes the game drop the changes made to the tactic since it last took it in, by hand or not: seen
// with the game's own screens too. This remembers the tactic before one and sets it again after.
public class TacticKeeper(
    ITacticsGameClient tactics, ITacticEditorGameClient editor, IOppositionInstructionsGameClient opposition,
    ITacticEditingService editing, IOppositionInstructionsService oppositionEditing) : ITacticKeeper
{
    private const string None = "None";
    private const string CheckIt = "Check get_tactics and get_opposition_instructions, and tell the user.";

    public async Task<KeptTactic> ReadAsync(CancellationToken cancellationToken = default)
    {
        // A busy game leaves names and roles out of the first answer.
        return await TryReadAsync(cancellationToken) ?? await TryReadAsync(cancellationToken)
            ?? throw new GameUnavailableException(
                "The game didn't give the whole tactic, which a set piece change can undo, so it couldn't be put back. Have the " +
                "user open the tactics screen once, with eleven players picked, and try again.");
    }

    public async Task<List<string>> PutBackAsync(KeptTactic kept, CancellationToken cancellationToken = default)
    {
        try
        {
            if (Same(await ReadAsync(cancellationToken), kept))
            {
                return [];
            }

            var problems = Problems(await editing.SetTacticAsync(kept.Tactic, true, cancellationToken), edit => edit.Steps);

            if (kept.Opposition.Count > 0)
            {
                problems.AddRange(Problems(await oppositionEditing.SetAsync(kept.Opposition, true, cancellationToken), edit => edit.Steps));
            }

            return problems.Count == 0 && Same(await ReadAsync(cancellationToken), kept)
                ? ["The game undid changes to the tactic or the opposition instructions; they were set again and read back the same."]
                : [$"The game undid changes to the tactic or the opposition instructions, and not all could be set again. {CheckIt} {string.Join(" ", problems)}".Trim()];
        }
        catch (Exception exception) when (exception is GameUnavailableException or GameRejectedException)
        {
            return [$"Whether the game undid changes to the tactic couldn't be read or set again: {exception.Message} {CheckIt}"];
        }
    }

    // Null when a part is missing.
    private async Task<KeptTactic?> TryReadAsync(CancellationToken cancellationToken)
    {
        var active = (await tactics.GetTacticsAsync(cancellationToken)).Active;
        var editable = await editor.GetTacticAsync(cancellationToken);
        var opponents = (await opposition.GetAsync(cancellationToken)).Players;

        if (active.Lineup.Count < TacticEditingService.LineupSize || active.MentalityKey is null || active.TeamInstructions.Count == 0
            || active.Lineup.Any(slot => slot.PlayerId is null || !IsWhole(slot.InPossession) || !IsWhole(slot.OutOfPossession)))
        {
            return null;
        }

        return new KeptTactic
        {
            Tactic = new TacticChanges
            {
                Slot = editable.ActiveSlot,
                Mentality = active.MentalityKey,
                TeamInstructions = active.TeamInstructions
                    .Where(instruction => instruction.Value is not null)
                    .OrderBy(instruction => instruction.Key, StringComparer.Ordinal)
                    .ToDictionary(instruction => instruction.Key, instruction => instruction.Value!),
                Lineup = active.Lineup.OrderBy(slot => slot.Index).Select(Change).ToList(),
                Bench = editable.Bench.TakeWhile(place => place.PlayerId is not null).Select(place => place.PlayerId!.Value).ToList()
            },
            Opposition = opponents.Where(player => player.UsesOwnInstructions).Select(Change).ToList()
        };
    }

    private static bool IsWhole(PositionAssignment assignment)
    {
        return assignment is { Position: not null, RoleKey: not null, Instructions: not null };
    }

    private static LineupChange Change(LineupPosition slot)
    {
        return new LineupChange
        {
            PlayerId = slot.PlayerId!.Value,
            Position = new() { InPossession = slot.InPossession.Position!.Code, OutOfPossession = slot.OutOfPossession.Position!.Code },
            Role = new() { InPossession = slot.InPossession.RoleKey, OutOfPossession = slot.OutOfPossession.RoleKey },
            Instructions = new() { InPossession = Keys(slot.InPossession), OutOfPossession = Keys(slot.OutOfPossession) },
            MarkingTarget = slot.OutOfPossession.Instructions!
                .Find(instruction => MarkingInstructions.NeedsTarget(instruction.Key))?.Target
        };
    }

    // The locked ones come with the role.
    private static List<string> Keys(PositionAssignment assignment)
    {
        return assignment.Instructions!.Where(instruction => !instruction.Locked).Select(instruction => instruction.Key).ToList();
    }

    private static OppositionPlayerChange Change(OppositionPlayer player)
    {
        return new OppositionPlayerChange
        {
            PlayerId = player.PlayerId,
            Instructions = new()
            {
                TightMarking = player.Instructions.TightMarking ?? None,
                TriggerPress = player.Instructions.TriggerPress ?? None,
                Tackling = player.Instructions.Tackling ?? None,
                ShowOntoFoot = player.Instructions.ShowOntoFoot ?? None
            }
        };
    }

    private static bool Same(KeptTactic one, KeptTactic other)
    {
        return JsonSerializer.Serialize(one) == JsonSerializer.Serialize(other);
    }

    private static List<string> Problems<TEdit>(Result<TEdit> result, Func<TEdit, List<TacticEditStep>> steps)
    {
        return result.IsFailed
            ? result.Errors.Select(error => error is ValidationError validation ? string.Join(" ", validation.ErrorMessages) : error.Message).ToList()
            : steps(result.Value)
                .Where(step => step.Status is EditStepStatus.Failed or EditStepStatus.Skipped)
                .Select(step => $"{step.Action} {step.Subject}: {step.Status}. {step.Detail}".Trim())
                .ToList();
    }
}
