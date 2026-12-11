using System.Text.Json;
using FootballManager.Infrastructure.Constants;
using FootballManager.Infrastructure.Dtos.Tactics.Editing;
using FootballManager.Infrastructure.Mappings;

namespace FootballManager.Infrastructure.Clients;

// What the game calls the things a tactic holds as numbers, read once per request: its enums for styles, mentalities,
// formations and roles, and the tactics screen's catalogs of team and player instructions; its names for a player's
// status flags; and its native events' ids.
internal sealed class GameVocabulary(GameBridge bridge)
{
    private Task<TacticKeys>? _keys;
    private Task<Dictionary<string, Dictionary<long, string>>>? _statusEnums;
    private Task<Dictionary<string, long>>? _nativeEvents;
    private Task<List<BridgeTeamInstructionDto>>? _teamInstructions;
    private Task<List<BridgePlayerInstructionGroupDto>>? _playerInstructions;

    public Task<TacticKeys> KeysAsync(CancellationToken cancellationToken)
    {
        return _keys ??= LoadKeysAsync(cancellationToken);
    }

    /// <summary>The game's names for a player's status flags (FM.UI.PlayerStatusFlag), by value.</summary>
    public async Task<Dictionary<long, string>> StatusKeysAsync(CancellationToken cancellationToken)
    {
        var enums = await (_statusEnums ??= LoadStatusEnumsAsync(cancellationToken));
        return enums.GetValueOrDefault(GameConstants.StatusFlagsEnum) ?? [];
    }

    /// <summary>The game's names for a player's ineligibility reasons (FM.UI.PlayerIneligibilityReasonFlag), by value.</summary>
    public async Task<Dictionary<long, string>> IneligibilityKeysAsync(CancellationToken cancellationToken)
    {
        var enums = await (_statusEnums ??= LoadStatusEnumsAsync(cancellationToken));
        return enums.GetValueOrDefault(GameConstants.IneligibilityReasonsEnum) ?? [];
    }

    /// <summary>The game only has these once its tactics screen has been opened.</summary>
    public Task<List<BridgeTeamInstructionDto>> TeamInstructionsAsync(CancellationToken cancellationToken)
    {
        return _teamInstructions ??= bridge.GetJsonAsync<List<BridgeTeamInstructionDto>>("/instructions", cancellationToken);
    }

    public Task<List<BridgePlayerInstructionGroupDto>> PlayerInstructionsAsync(CancellationToken cancellationToken)
    {
        return _playerInstructions ??= bridge.GetJsonAsync<List<BridgePlayerInstructionGroupDto>>("/player-instructions", cancellationToken);
    }

    private async Task<TacticKeys> LoadKeysAsync(CancellationToken cancellationToken)
    {
        var enums = await bridge.GetJsonAsync<Dictionary<string, Dictionary<string, JsonElement>>>(
            $"/enums?types={Uri.EscapeDataString(string.Join(',', TacticConstants.Enums))}", cancellationToken);

        return TacticKeys.From(enums);
    }

    private async Task<Dictionary<string, Dictionary<long, string>>> LoadStatusEnumsAsync(CancellationToken cancellationToken)
    {
        var types = string.Join(',', GameConstants.StatusFlagsEnum, GameConstants.IneligibilityReasonsEnum);
        var enums = await bridge.GetJsonAsync<Dictionary<string, Dictionary<string, long>>>(
            $"/enums?types={Uri.EscapeDataString(types)}", cancellationToken);

        var result = new Dictionary<string, Dictionary<long, string>>();

        foreach (var (enumName, entries) in enums)
        {
            var keys = new Dictionary<long, string>();

            foreach (var (name, value) in entries)
            {
                keys.TryAdd(value, name);
            }

            result[enumName] = keys;
        }

        return result;
    }

    /// <summary>The id of one of the game's native events (FM.GamePlugin.InteropEventIDs) by name, null when it has none.</summary>
    public async Task<long?> NativeEventAsync(string name, CancellationToken cancellationToken)
    {
        var events = await (_nativeEvents ??= LoadNativeEventsAsync(cancellationToken));
        return events.TryGetValue(name, out var id) ? id : null;
    }

    private async Task<Dictionary<string, long>> LoadNativeEventsAsync(CancellationToken cancellationToken)
    {
        var enums = await bridge.GetJsonAsync<Dictionary<string, Dictionary<string, long>>>(
            $"/enums?types={Uri.EscapeDataString(InboxConstants.NativeEvents)}", cancellationToken);

        return enums.GetValueOrDefault(InboxConstants.NativeEvents) ?? [];
    }
}
