using System.Text.Json;
using FootballManager.Domain.Tactics.Editing;
using FootballManager.Infrastructure.Dtos;
using FootballManager.Infrastructure.Dtos.Tactics.Editing;

namespace FootballManager.Infrastructure.Clients;

// The values the game's dropdowns offer and hold, by key: a tactic's settings, whether it's the active one or the
// match's.
internal static class OptionValues
{
    /// <summary>A dropdown's options as keys and labels; options the game's enum doesn't name are left out.</summary>
    public static List<TacticOption> Choices(IEnumerable<BridgeOptionDto>? options, IReadOnlyDictionary<long, string> names)
    {
        return (options ?? [])
            .Select(Unwrap)
            .OfType<BridgeOptionDto>()
            .Where(option => option.PropertyValue is { } id && names.ContainsKey(id))
            .DistinctBy(option => option.PropertyValue)
            .Select(option => new TacticOption(names[option.PropertyValue!.Value], option.DisplayValue))
            .ToList();
    }

    public static BridgeOptionDto? Unwrap(BridgeOptionDto? option)
    {
        return option?.RowData ?? option;
    }

    /// <summary>A write's value before and after, by key.</summary>
    public static WriteOutcome Outcome(BridgeWriteResultDto result, IReadOnlyDictionary<long, string> names)
    {
        return new WriteOutcome(Key(names, (long?)ValueOf(result.Before)), Key(names, (long?)ValueOf(result.After)));
    }

    /// <summary>A number, or a dropdown option's value.</summary>
    public static ulong? ValueOf(JsonElement? value)
    {
        return value switch
        {
            { ValueKind: JsonValueKind.Number } number when number.TryGetUInt64(out var id) => id,
            { ValueKind: JsonValueKind.Object } option when option.TryGetProperty("PropertyValue", out var inner) => ValueOf(inner),
            _ => null
        };
    }

    public static string? Key(IReadOnlyDictionary<long, string> names, long? id)
    {
        return id is { } value ? names.GetValueOrDefault(value) : null;
    }

    public static string? Key(IReadOnlyDictionary<ulong, string> names, ulong? id)
    {
        return id is { } value ? names.GetValueOrDefault(value) : null;
    }
}
