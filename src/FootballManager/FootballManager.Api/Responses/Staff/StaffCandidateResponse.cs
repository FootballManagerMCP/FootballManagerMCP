namespace FootballManager.Api.Responses.Staff;

public sealed class StaffCandidateResponse
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public string? Job { get; set; }
    public int? Age { get; set; }
    public string? Nationality { get; set; }
    public string? Club { get; set; }
    public string? Wage { get; set; }
    public long? WeeklyWageGbp { get; set; }
    public string? ContractEnd { get; set; }
    public Dictionary<string, int> Attributes { get; set; } = [];
}
