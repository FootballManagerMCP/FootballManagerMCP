namespace FootballManager.Api.Requests.Staff;

public sealed class StaffSearchRequest
{
    public string? Role { get; set; }
    public string? Employment { get; set; }
    public bool? FirstTeam { get; set; }
    public bool? Reserves { get; set; }
    public bool? YouthTeam { get; set; }
    public Dictionary<string, int>? MinimumAttributes { get; set; }
    public string? SortBy { get; set; }
    public bool Descending { get; set; } = true;
    public int Offset { get; set; }
    public int Limit { get; set; } = 20;
}
