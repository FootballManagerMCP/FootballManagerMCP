using System.ComponentModel;
using System.Net.Http.Json;
using ModelContextProtocol.Server;

namespace McpServer.Tools;

[McpServerToolType]
public static class StaffTools
{
    private const string StaffAttributes = "Attacking, Defending, Possession, Tactical, Technical, Fitness, Goalkeeping, SetPieces, " +
                 "WorkingWithYoungsters, Adaptability, Determination, Authority, Motivating, PeopleManagement, " +
                 "TacticalKnowledge, JudgingPlayerAbility, JudgingPlayerPotential, JudgingStaffAbility, Negotiating, " +
                 "AnalysingData, Physiotherapy, SportsScience";
    private const string StaffRoles = "Any, Manager, AssistantManager, HeadOfYouthDevelopment, Coach, GoalkeepingCoach, SetPieceCoach, " +
                 "FitnessCoach, HeadPerformanceAnalyst, PerformanceAnalyst, DirectorOfFootball, TechnicalDirector, " +
                 "Scout, RecruitmentAnalyst, LoanManager, Physio, SportsScientist";

    [McpServerTool(Name = "run_staff_search")]
    [Description("Preview the active FM Staff Recruitment filters and a new plan. Only use apply=true after agreement " +
                 "to change the supplied role, employment or team interest options and return candidates. Omitted FM " +
                 "options and other game filters are preserved. Team interest does not guarantee job acceptance. " +
                 "Minimum attributes and sorting apply in the API to at most FM's first 10000 rows. Repeat them when " +
                 "paging with get_staff_search_results. A preview reports the existing count.")]
    public static async Task<string> RunStaffSearch(
        IHttpClientFactory httpFactory,
        [Description("FM staff role. Use Scout for chief scouts too. Options: " + StaffRoles)]
        string? role = null,
        [Description("Any, Unemployed, ByClub or ByNation.")]
        string? employment = null,
        bool? firstTeam = null, bool? reserves = null, bool? youthTeam = null,
        [Description("All minimum ratings (1-20) must match. Available keys: " + StaffAttributes)]
        Dictionary<string, int>? minimumAttributes = null,
        [Description("Name, Age, Wage or one attribute. Defaults to FM order.")]
        string? sortBy = null,
        bool descending = true, int offset = 0, [Description("1-100")] int limit = 20,
        bool apply = false, CancellationToken cancellationToken = default)
    {
        var http = httpFactory.CreateClient("FootballManagerApi");
        var response = await http.PutAsJsonAsync($"/api/v1/staff/search?apply={apply.ToString().ToLowerInvariant()}",
            new { role, employment, firstTeam, reserves, youthTeam, minimumAttributes, sortBy, descending, offset, limit },
            cancellationToken);
        return await response.ReadContentOrError();
    }

    [McpServerTool(Name = "get_staff_search_results")]
    [Description("Read the current Staff Recruitment results without changing FM. Includes visible attributes, " +
                 "job, club, wage and contract end. Filtering and sorting scan up to FM's first 10000 rows before paging. " +
                 "Repeat minimumAttributes and sortBy on each page. Check truncated before treating results as exhaustive.")]
    public static async Task<string> GetStaffSearchResults(
        IHttpClientFactory httpFactory,
        [Description("All minimum ratings (1-20) must match. Available keys: " + StaffAttributes)]
        Dictionary<string, int>? minimumAttributes = null,
        [Description("Name, Age, Wage or one attribute. Defaults to FM order.")]
        string? sortBy = null,
        bool descending = true, int offset = 0, [Description("1-100")] int limit = 20,
        CancellationToken cancellationToken = default)
    {
        var http = httpFactory.CreateClient("FootballManagerApi");
        var query = $"offset={offset}&limit={limit}&descending={descending}";
        if (sortBy != null)
        {
            query += $"&sortBy={Uri.EscapeDataString(sortBy)}";
        }

        foreach (var (key, value) in minimumAttributes ?? [])
        {
            query += $"&minimumAttributes[{Uri.EscapeDataString(key)}]={value}";
        }

        var response = await http.GetAsync($"/api/v1/staff/search?{query}", cancellationToken);
        return await response.ReadContentOrError();
    }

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
