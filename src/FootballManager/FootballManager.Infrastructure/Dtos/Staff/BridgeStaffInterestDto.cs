using System.Text.Json.Serialization;

namespace FootballManager.Infrastructure.Dtos.Staff;

internal sealed class BridgeStaffInterestDto
{
    [JsonPropertyName("PersonFilter.FilterExcludeOptionsList")]
    public List<BridgeStaffInterestOptionDto>? Options { get; set; }

    public int? PersonListCount { get; set; }
}
