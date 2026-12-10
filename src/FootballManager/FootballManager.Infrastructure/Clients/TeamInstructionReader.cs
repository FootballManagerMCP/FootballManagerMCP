using System.Globalization;
using System.Text.Json;
using FootballManager.Domain.Tactics.Editing;
using FootballManager.Infrastructure.Constants;
using FootballManager.Infrastructure.Dtos.Tactics;
using FootballManager.Infrastructure.Dtos.Tactics.Editing;
using Mapster;

namespace FootballManager.Infrastructure.Clients;

// A tactic's team instructions by key, each with the options the tactics screen offers and the one the tactic holds.
// The tactic holds an option as its property id, read per instruction id. The active tactic's unless told otherwise.
internal sealed class TeamInstructionReader(GameBridge bridge, GameVocabulary vocabulary)
{
    public Task<List<TeamInstructionOptions>> ReadAsync(CancellationToken cancellationToken)
    {
        return ReadAsync(() => BridgeQuery.OnActiveTactic(), cancellationToken);
    }

    /// <summary>The instructions of the tactic the queries from <paramref name="tactic"/> are based on.</summary>
    public async Task<List<TeamInstructionOptions>> ReadAsync(Func<BridgeQuery> tactic, CancellationToken cancellationToken)
    {
        var catalog = vocabulary.TeamInstructionsAsync(cancellationToken);
        var values = bridge.GetListAsync<BridgeInstructionValueDto>(
            tactic()
                .Each(TacticConstants.TeamInstructionId, 0, TacticConstants.TeamInstructionIdCount - 1)
                .Props([TacticConstants.SelectedTeamInstruction]),
            cancellationToken,
            gapsExpected: true);

        await Task.WhenAll(catalog, values);

        // The rows come in instruction id order.
        var held = (await values).Items;
        var entries = (await catalog).Where(entry => entry.Instruction is not null && entry.TeamInstructionId is not null).ToList();
        var chosen = entries.ToDictionary(entry => entry, entry => held.ElementAtOrDefault(entry.TeamInstructionId!.Value)?.Values.TeamInstruction);

        // A tactic can hold an option the screen lists under another name (a style's reset sets CrossingStyleNone where
        // the screen offers CrossingNone): those go by the game's property name.
        var unlisted = chosen.Values.OfType<ulong>().Where(id => !entries.Any(entry => entry.Options.Any(option => option.Id == id))).ToList();
        var names = await bridge.GetNamesAsync(unlisted, cancellationToken);

        return entries.Select(entry =>
        {
            var instruction = entry.Adapt<TeamInstructionOptions>();
            var id = chosen[entry];
            instruction.Current = OptionKey(entry, id) ?? (id is { } value ? names.GetValueOrDefault(Format(value)) ?? Format(value) : null);
            return instruction;
        }).ToList();
    }

    /// <summary>
    /// The main instructions by the game's property names, for when the tactics screen's catalog isn't there: the game
    /// only has it once that screen has been opened. <paramref name="settings"/> holds each one's option id.
    /// </summary>
    public async Task<Dictionary<string, string?>> ReadPlainAsync(BridgeTacticOverviewDto settings, CancellationToken cancellationToken)
    {
        var chosen = settings.TeamInstructions
            .Where(instruction => instruction.Value.ValueKind == JsonValueKind.Number && instruction.Value.TryGetUInt64(out _))
            .ToDictionary(instruction => instruction.Key, instruction => instruction.Value.GetUInt64());

        var names = await bridge.GetNamesAsync(chosen.Values, cancellationToken);

        return chosen.ToDictionary(instruction => instruction.Key, instruction => names.GetValueOrDefault(Format(instruction.Value)));
    }

    /// <summary>The key of the catalog's option with <paramref name="id"/>, or null.</summary>
    public static string? OptionKey(BridgeTeamInstructionDto entry, ulong? id)
    {
        return id is null ? null : entry.Options.FirstOrDefault(option => option.Id == id)?.Option;
    }

    private static string Format(ulong value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }
}
