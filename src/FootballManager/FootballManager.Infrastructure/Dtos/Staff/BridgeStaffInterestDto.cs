using System.Text.Json.Serialization;

namespace FootballManager.Infrastructure.Dtos.Staff;

internal sealed class BridgeStaffInterestDto
{
    [JsonPropertyName("PersonFilter.FilterExcludeOptionsList")]
    public List<BridgeStaffInterestOptionDto>? Options { get; set; }

    [JsonPropertyName("PersonFilter.FilterRuleStaffRole.FilterValue.ID")]
    public int? Role { get; set; }

    [JsonPropertyName("PersonFilter.FilterRuleEmployed.FilterValue.ID")]
    public int? Employment { get; set; }

    public int? PersonListCount { get; set; }
}
