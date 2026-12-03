using System.Text.Json.Serialization;
using FootballManager.Infrastructure.Constants;

namespace FootballManager.Infrastructure.Dtos.Teams;

/// <summary>A team's formation analysis, as the game's Data Hub reads it.</summary>
internal sealed class BridgeFormationAnalysisDto
{
    [JsonPropertyName(GameConstants.Name)]
    public string? Name { get; set; }

    [JsonPropertyName(PreparationConstants.ExpectedFormations)]
    public BridgeExpectedFormationsDto? Formations { get; set; }
}

internal sealed class BridgeExpectedFormationsDto
{
    public BridgeFormationPhasesDto? FormationsUsed { get; set; }
    public BridgeFormationPhasesDto? FormationsFaced { get; set; }
}

internal sealed class BridgeFormationPhasesDto
{
    public List<BridgeFormationRowDto>? InPossessionFormations { get; set; }
    public List<BridgeFormationRowDto>? OutPossessionFormations { get; set; }
}

/// <summary>One shape in one phase. ChancesCreated is chances for in possession, chances against out of it.</summary>
internal sealed class BridgeFormationRowDto
{
    public string? FormationType { get; set; }
    public int? FormationUsedMinutes { get; set; }
    public double? FormationUsedPercentage { get; set; }
    public int? FormationStarted { get; set; }
    public int? ChancesCreated { get; set; }

    /// <summary>Minutes per chance; 0 when there was none.</summary>
    public int? FormationChancesFrequency { get; set; }
}
