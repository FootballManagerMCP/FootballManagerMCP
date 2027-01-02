using System.Text.Json;
using System.Text.Json.Serialization;
using FootballManager.Infrastructure.Constants;

namespace FootballManager.Infrastructure.Dtos.Staff;

internal sealed class BridgeStaffCandidateDto
{
    [JsonPropertyName(GameConstants.UniqueId)]
    public long? Id { get; set; }
    public string? Name { get; set; }
    public int? Age { get; set; }

    [JsonPropertyName(StaffConstants.Nationality)]
    public string? Nationality { get; set; }

    [JsonPropertyName(StaffConstants.Job)]
    public string? Job { get; set; }

    [JsonPropertyName("Club.Name")]
    public string? Club { get; set; }

    [JsonPropertyName(CompetitionConstants.Wage)]
    public BridgeOptionDto? Pay { get; set; }

    [JsonPropertyName(CompetitionConstants.ContractEndDate)]
    public string? ContractEnd { get; set; }

    [JsonPropertyName(CompetitionConstants.ContractHasEndDate)]
    public bool? HasEndDate { get; set; }

    public bool? CanViewNonPlayerAttributes { get; set; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement> Ratings { get; set; } = [];
}
