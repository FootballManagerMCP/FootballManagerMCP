namespace FootballManager.Api.Responses.Scouting;

/// <summary>
/// The season's scouting budget and spending, in pounds sterling: the unit the game keeps money in, whatever currency
/// its screens show.
/// </summary>
public class ScoutingBudgetResponse
{
    public required string Currency { get; set; }
    public long? Budget { get; set; }
    public long? SpentThisSeason { get; set; }
    public long? SpentThisMonth { get; set; }

    /// <summary>Amounts formatted by Football Manager in its configured currency, when available.</summary>
    public string? BudgetDisplay { get; set; }
    public string? SpentThisSeasonDisplay { get; set; }
    public string? SpentThisMonthDisplay { get; set; }
    public string? RemainingDisplay { get; set; }
    public long? Remaining { get; set; }
    public int? SpentPercentage { get; set; }
}
