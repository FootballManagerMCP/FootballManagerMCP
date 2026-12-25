namespace FootballManager.Infrastructure.Dtos.Matches;

internal sealed class BridgeHeatMapDto
{
    /// <summary>The heat per cell: columns from the team's left to its right, each from its own goal line up.</summary>
    public List<List<double>>? SubjectTeamPlayerData { get; set; }
}
