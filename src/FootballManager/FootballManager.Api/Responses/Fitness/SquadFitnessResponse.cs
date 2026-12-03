namespace FootballManager.Api.Responses.Fitness;

public class SquadFitnessResponse
{
    public string TeamName { get; set; } = string.Empty;
    public List<PlayerFitnessResponse> Players { get; set; } = [];
}

public class PlayerFitnessResponse
{
    public int? PlayerId { get; set; }
    public string? Name { get; set; }
    public int? Condition { get; set; }
    public string? ConditionLabel { get; set; }
    public int? Sharpness { get; set; }
    public string? SharpnessLabel { get; set; }
    public int? Fatigue { get; set; }
    public string? MatchLoad { get; set; }
    public int? InjuryRisk { get; set; }
    public string? InjuryRiskReason { get; set; }
    public string? InjuryRiskNote { get; set; }
    public PlayerInjuryResponse? Injury { get; set; }
}

public class PlayerInjuryResponse
{
    public string? Description { get; set; }
    public string? Cause { get; set; }
    public string? ReceivedIn { get; set; }
    public string? Date { get; set; }
    public int? ReturnDays { get; set; }
    public string? Return { get; set; }
    public string? NextMatchAdvice { get; set; }
    public bool? IsRecurring { get; set; }
}
