using System.Text.Json.Serialization;
using FootballManager.Infrastructure.Constants;

namespace FootballManager.Infrastructure.Dtos.Tactics.Editing;

/// <summary>A lineup slot's marking target: the instruction, the value it holds and the options the screen lists for it.</summary>
internal sealed class BridgeMarkingTargetsDto
{
    [JsonPropertyName(TacticConstants.SelectedPlayerInstruction)]
    public ulong? Instruction { get; set; }

    /// <summary>A position's mask (0 for none), or an opponent's place in the list (-1 for none).</summary>
    [JsonPropertyName(TacticConstants.PlayerInstructionTarget)]
    public long? Target { get; set; }

    [JsonPropertyName(TacticConstants.PlayerInstructionTargets)]
    public List<BridgeOptionDto>? Options { get; set; }
}
