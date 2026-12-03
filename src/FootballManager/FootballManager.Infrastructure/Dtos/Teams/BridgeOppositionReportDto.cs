using System.Text.Json.Serialization;
using FootballManager.Infrastructure.Constants;

namespace FootballManager.Infrastructure.Dtos.Teams;

/// <summary>A team's opposition report overview and bans, as the team report reads them.</summary>
internal sealed class BridgeOppositionReportDto
{
    [JsonPropertyName(PreparationConstants.Strengths)]
    public List<BridgeProConDto>? Strengths { get; set; }

    [JsonPropertyName(PreparationConstants.Weaknesses)]
    public List<BridgeProConDto>? Weaknesses { get; set; }

    [JsonPropertyName(PreparationConstants.Assessment)]
    public string? Assessment { get; set; }

    [JsonPropertyName(PreparationConstants.KeyPlayerId)]
    public int? KeyPlayerId { get; set; }

    [JsonPropertyName(PreparationConstants.KeyPlayerName)]
    public string? KeyPlayerName { get; set; }

    [JsonPropertyName(PreparationConstants.ReportScout)]
    public string? Scout { get; set; }

    [JsonPropertyName(PreparationConstants.ReturnsNote)]
    public string? ReturnsNote { get; set; }

    [JsonPropertyName(PreparationConstants.Bans)]
    public List<BridgeBanDto>? Bans { get; set; }
}

/// <summary>One strength or weakness: a short topic and the scout's sentence.</summary>
internal sealed class BridgeProConDto
{
    public string? ProConsShortString { get; set; }
    public string? ProConsLongString { get; set; }
}

internal sealed class BridgeBanDto
{
    public string? ActiveBanReason { get; set; }
    public int? ActiveBanMatchesRemaining { get; set; }
    public BridgeBanScopeDto? BanScope { get; set; }
}

internal sealed class BridgeBanScopeDto
{
    public string? BanScopeString { get; set; }
}

/// <summary>A player the report names (a ban's player), read through its path.</summary>
internal sealed class BridgeReportPlayerDto
{
    [JsonPropertyName(GameConstants.UniqueId)]
    public int? Id { get; set; }

    [JsonPropertyName(GameConstants.Name)]
    public string? Name { get; set; }
}

/// <summary>An injured player of the team's injury list.</summary>
internal sealed class BridgeInjuredPlayerDto
{
    [JsonPropertyName(GameConstants.UniqueId)]
    public int? Id { get; set; }

    [JsonPropertyName(GameConstants.Name)]
    public string? Name { get; set; }

    [JsonPropertyName(GameConstants.Positions)]
    public string? Positions { get; set; }

    [JsonPropertyName(PreparationConstants.InjuryDescription)]
    public string? Injury { get; set; }

    [JsonPropertyName(PreparationConstants.InjuryReturn)]
    public string? Return { get; set; }

    [JsonPropertyName(PreparationConstants.InjuryReturnDays)]
    public int? ReturnDays { get; set; }
}
