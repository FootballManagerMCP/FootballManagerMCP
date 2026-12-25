namespace FootballManager.Infrastructure.Dtos.Matches;

internal sealed class BridgePassMapPlayerDto
{
    public BridgeChartPlayerDto? PlayerMatchData { get; set; }
    public List<BridgePassCombinationDto>? PassCombinations { get; set; }
    public int? TotalPassCombinations { get; set; }
    public int? PassCompletionPercentage { get; set; }
}
