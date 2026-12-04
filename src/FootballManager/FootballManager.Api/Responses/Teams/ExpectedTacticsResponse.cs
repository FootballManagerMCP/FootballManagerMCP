namespace FootballManager.Api.Responses.Teams;

public class ExpectedTacticsResponse
{
    public int TeamId { get; set; }
    public string TeamName { get; set; } = string.Empty;
    public string? Style { get; set; }
    public string? StyleDescription { get; set; }
    public List<string> InPossessionInstructions { get; set; } = [];
    public List<string> OutOfPossessionInstructions { get; set; } = [];
    public ManagerProfileResponse? Manager { get; set; }
}

public class ManagerProfileResponse
{
    public int? PersonId { get; set; }
    public string? Name { get; set; }
    public int? Age { get; set; }
    public string? CoachingStyle { get; set; }
    public string? LikelyStyle { get; set; }
    public string? PreferredFormation { get; set; }
    public string? SecondaryFormation { get; set; }
    public string? PreferredOutOfPossessionFormation { get; set; }
    public string? SecondaryOutOfPossessionFormation { get; set; }
    public string? PreferredAttackingFormation { get; set; }
    public string? PreferredDefensiveFormation { get; set; }
    public string? PreferredMentality { get; set; }
    public string? Personality { get; set; }
    public List<string> TendsTo { get; set; } = [];
    public List<string> TendsNotTo { get; set; } = [];
}
