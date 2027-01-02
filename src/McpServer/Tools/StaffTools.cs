using System.ComponentModel;
using System.Net.Http.Json;
using ModelContextProtocol.Server;

namespace McpServer.Tools;

[McpServerToolType]
public static class StaffTools
{
    [McpServerTool(Name = "get_staff_interest")]
    [Description("Read the Staff Recruitment interest checkboxes and total people found under the current filters. " +
                 "Team interest does not guarantee willingness to accept a specific job.")]
    public static async Task<string> GetStaffInterest(IHttpClientFactory httpFactory, CancellationToken cancellationToken)
    {
        var http = httpFactory.CreateClient("FootballManagerApi");
        var response = await http.GetAsync("/api/v1/staff/interest", cancellationToken);
        return await response.ReadContentOrError();
    }

    [McpServerTool(Name = "set_staff_interest")]
    [Description("Set all three Staff Recruitment interest checkboxes and apply the current search. " +
                 "Pass true for each team to include. Keeps the other filters and returns the selection and total people found. " +
                 "Dry run by default. Show the plan and use apply=true only after agreement. " +
                 "Changes the in-game search only. Team interest does not guarantee acceptance of a specific job.")]
    public static async Task<string> SetStaffInterest(IHttpClientFactory httpFactory,
        bool firstTeam, bool reserves, bool youthTeam, bool apply = false, CancellationToken cancellationToken = default)
    {
        var http = httpFactory.CreateClient("FootballManagerApi");
        var response = await http.PutAsJsonAsync($"/api/v1/staff/interest?apply={apply.ToString().ToLowerInvariant()}",
            new { firstTeam, reserves, youthTeam }, cancellationToken);
        return await response.ReadContentOrError();
    }

    [McpServerTool(Name = "get_staff")]
    [Description("Get the user's club staff from their running Football Manager 27 save, read live from the game: " +
                 "department headcounts against the board's limits and vacancies (Coaching, Recruitment, Medical); " +
                 "every training coaching category (AttackingTactical, AttackingTechnical, DefendingTactical, " +
                 "DefendingTechnical, PossessionTactical, PossessionTechnical, Goalkeeping, Fitness, SetPieces) with " +
                 "its lead rating (0-20, the game's stars where 20 = five stars), workload (Light, Average, Heavy, " +
                 "VeryHeavy) and assigned coaches; and each staff member with their job, department, coaching badge, " +
                 "contract (wage in GBP and display currency, dates, type), assigned coaching categories and visible " +
                 "attributes (coaching, mental, scouting/recruitment, medical). Fails with a 503 when the game isn't " +
                 "running or no save is loaded.")]
    public static async Task<string> GetStaff(
        IHttpClientFactory httpFactory,
        [Description("Filter by department: Coaching, Recruitment or Medical. Leave out for all departments.")]
        string? department = null,
        [Description("False (the default) returns senior/first-team staff; true returns staff across all club teams.")]
        bool includeAllTeams = false)
    {
        var http = httpFactory.CreateClient("FootballManagerApi");

        var parameters = new List<string>();

        if (!string.IsNullOrWhiteSpace(department))
        {
            parameters.Add($"department={Uri.EscapeDataString(department)}");
        }

        if (includeAllTeams)
        {
            parameters.Add("includeAllTeams=true");
        }

        var query = parameters.Count > 0 ? "?" + string.Join('&', parameters) : string.Empty;
        var response = await http.GetAsync($"/api/v1/staff{query}");
        return await response.ReadContentOrError();
    }
}
