using System.Text.Json.Serialization;
using FootballManager.Infrastructure.Constants;

namespace FootballManager.Infrastructure.Dtos.Tactics;

/// <summary>One lineup slot of the active tactic in one phase (in or out of possession).</summary>
internal sealed class BridgeLineupSlotDto
{
    [JsonPropertyName(TacticConstants.LineupPlayerId)]
    public int? PlayerId { get; set; }

    [JsonPropertyName(TacticConstants.LineupPlayerName)]
    public string? PlayerName { get; set; }

    /// <summary>A position mask (see PositionMasks).</summary>
    [JsonPropertyName(TacticConstants.PositionValue)]
    public ulong? Position { get; set; }

    /// <summary>A role mask: one bit per role, numbered separately in and out of possession.</summary>
    [JsonPropertyName(TacticConstants.RoleValue)]
    public ulong? Role { get; set; }

    /// <summary>
    /// The role as the place's position holds it, the same mask: in a match's tactic, a substitute who has come on has his
    /// role here while the role value is 0.
    /// </summary>
    [JsonPropertyName(TacticConstants.PositionRole)]
    public ulong? PositionRole { get; set; }

    [JsonPropertyName(TacticConstants.LineupRoleRating)]
    public BridgeRatingDto? Rating { get; set; }
}
