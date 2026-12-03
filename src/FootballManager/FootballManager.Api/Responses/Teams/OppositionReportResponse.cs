namespace FootballManager.Api.Responses.Teams;

public class OppositionReportResponse
{
    public int TeamId { get; set; }
    public string TeamName { get; set; } = string.Empty;
    public string? Scout { get; set; }
    public string? Assessment { get; set; }
    public ReportPlayerResponse? KeyPlayer { get; set; }
    public List<ReportNoteResponse> Strengths { get; set; } = [];
    public List<ReportNoteResponse> Weaknesses { get; set; } = [];
    public List<InjuredPlayerResponse> Injuries { get; set; } = [];
    public string? ReturnsNote { get; set; }
    public List<BannedPlayerResponse> Suspensions { get; set; } = [];
}

public class ReportPlayerResponse
{
    public int? PlayerId { get; set; }
    public string? Name { get; set; }
}

public class ReportNoteResponse
{
    public string Topic { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
}

public class InjuredPlayerResponse
{
    public int? PlayerId { get; set; }
    public string? Name { get; set; }
    public string? Positions { get; set; }
    public string? Injury { get; set; }
    public string? Return { get; set; }
    public int? ReturnDays { get; set; }
}

public class BannedPlayerResponse
{
    public int? PlayerId { get; set; }
    public string? Name { get; set; }
    public string? Reason { get; set; }
    public int? MatchesRemaining { get; set; }
    public string? Scope { get; set; }
}
