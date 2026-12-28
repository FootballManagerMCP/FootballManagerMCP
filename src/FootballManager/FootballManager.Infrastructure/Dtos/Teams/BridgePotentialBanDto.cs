namespace FootballManager.Infrastructure.Dtos.Teams;

/// <summary>One entry of a team's list of players close to a ban for yellow cards.</summary>
internal sealed class BridgePotentialBanDto
{
    public int? PotentialBanYellowsAccumulated { get; set; }
    public int? PotentialBanYellowsMax { get; set; }
    public string? Description { get; set; }
    public BridgeBanScopeDto? BanScope { get; set; }
    public BridgeReferenceDto? PotentialBanNextFixtureAtRisk { get; set; }
}
