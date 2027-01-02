using FootballManager.Api.Requests.Staff;

namespace FootballManager.Api.Responses.Staff;

public sealed class StaffInterestResponse
{
    public bool FirstTeam { get; set; }
    public bool Reserves { get; set; }
    public bool YouthTeam { get; set; }
    public StaffInterestRequest? Planned { get; set; }
    public bool? Applied { get; set; }
    public int PeopleFound { get; set; }
}
