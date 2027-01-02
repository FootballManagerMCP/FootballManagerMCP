namespace FootballManager.Api.Requests.Staff;

public sealed class StaffInterestRequest
{
    public required bool FirstTeam { get; init; }
    public required bool Reserves { get; init; }
    public required bool YouthTeam { get; init; }
}
