using System.Text.Json.Serialization;
using FootballManager.Infrastructure.Constants;

namespace FootballManager.Infrastructure.Dtos.Teams;

/// <summary>A team's expected line-up for one phase, as the opposition report reads it.</summary>
internal sealed class BridgeExpectedTacticValuesDto
{
    [JsonPropertyName(GameConstants.Name)]
    public string? Name { get; set; }

    [JsonPropertyName(PreparationConstants.ExpectedTactic)]
    public BridgeExpectedTacticDto? Tactic { get; set; }
}

internal sealed class BridgeExpectedTacticDto
{
    public string? FormationType { get; set; }
    public string? TacticSummaryString { get; set; }
    public List<BridgeExpectedSlotDto>? Players { get; set; }
}

internal sealed class BridgeExpectedSlotDto
{
    /// <summary>A position mask (see PositionMasks).</summary>
    public ulong? Position { get; set; }

    /// <summary>A role mask with the duty's flag added.</summary>
    public ulong? Role { get; set; }

    [JsonPropertyName(PreparationConstants.ExpectedPlayer)]
    public BridgeReferenceDto? Player { get; set; }
}

/// <summary>A player of the expected line-up, read through its slot.</summary>
internal sealed class BridgeExpectedPlayerDto
{
    [JsonPropertyName(GameConstants.UniqueId)]
    public int? Id { get; set; }

    [JsonPropertyName(GameConstants.Name)]
    public string? Name { get; set; }
}
