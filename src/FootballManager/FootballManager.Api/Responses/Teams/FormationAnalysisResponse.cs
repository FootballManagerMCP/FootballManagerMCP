namespace FootballManager.Api.Responses.Teams;

public class FormationAnalysisResponse
{
    public int TeamId { get; set; }
    public string TeamName { get; set; } = string.Empty;

    /// <summary>The team's own shapes.</summary>
    public FormationPhasesResponse Used { get; set; } = new();

    /// <summary>Its opponents' shapes.</summary>
    public FormationPhasesResponse Faced { get; set; } = new();
}

/// <summary>In possession, chances are chances for; out of possession, chances against.</summary>
public class FormationPhasesResponse
{
    public List<FormationUsageResponse> InPossession { get; set; } = [];
    public List<FormationUsageResponse> OutOfPossession { get; set; } = [];
}

public class FormationUsageResponse
{
    public string Formation { get; set; } = string.Empty;
    public int Minutes { get; set; }
    public double MinutesPercentage { get; set; }
    public int Starts { get; set; }
    public int Chances { get; set; }
    public int? MinutesPerChance { get; set; }
}
