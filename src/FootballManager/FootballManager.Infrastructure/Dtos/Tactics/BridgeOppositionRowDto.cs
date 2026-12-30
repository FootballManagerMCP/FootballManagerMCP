using System.Text.Json.Serialization;
using FootballManager.Infrastructure.Constants;

namespace FootballManager.Infrastructure.Dtos.Tactics;

/// <summary>A row of the opposition instructions screen: a player of the expected eleven, or a position.</summary>
internal sealed class BridgeOppositionRowDto
{
    [JsonPropertyName(OppositionConstants.PlayerId)]
    public int? PlayerId { get; set; }

    [JsonPropertyName(OppositionConstants.PlayerName)]
    public string? PlayerName { get; set; }

    /// <summary>The place in the expected line-up; -1 for a position's row.</summary>
    [JsonPropertyName(OppositionConstants.Index)]
    public int? Index { get; set; }

    /// <summary>The position's mask, side included.</summary>
    [JsonPropertyName(OppositionConstants.Position)]
    public ulong? Position { get; set; }

    [JsonPropertyName(OppositionConstants.UsesOwnInstructions)]
    public bool? UsesOwnInstructions { get; set; }

    // The options' values; 0 for none.
    [JsonPropertyName(OppositionConstants.Marking)]
    public long? Marking { get; set; }

    [JsonPropertyName(OppositionConstants.Pressing)]
    public long? Pressing { get; set; }

    [JsonPropertyName(OppositionConstants.Tackling)]
    public long? Tackling { get; set; }

    [JsonPropertyName(OppositionConstants.ShowOntoFoot)]
    public long? ShowOntoFoot { get; set; }
}
