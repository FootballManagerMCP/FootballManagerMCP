using FootballManager.Domain.Staff;

namespace FootballManager.Api.Responses.Staff;

public sealed class StaffSearchResponse
{
    public bool Applied { get; set; }
    public StaffSearchFilters Before { get; set; } = null!;
    public StaffSearchFilters Planned { get; set; } = null!;
    public Dictionary<string, int> MinimumAttributes { get; set; } = [];
    public string? SortBy { get; set; }
    public bool Descending { get; set; }
    public int PeopleFound { get; set; }
    public int Available { get; set; }
    public bool Truncated => Available < PeopleFound;
    public int? Matching { get; set; }
    public int Offset { get; set; }
    public int Limit { get; set; }
    public List<StaffCandidateResponse>? Candidates { get; set; }
}
