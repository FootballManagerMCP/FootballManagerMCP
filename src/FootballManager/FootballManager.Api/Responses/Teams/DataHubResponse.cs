namespace FootballManager.Api.Responses.Teams;

public class DataHubResponse
{
    public int TeamId { get; set; }
    public string TeamName { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public List<PerformanceAreaResponse> Areas { get; set; } = [];
    public List<KeyFindingResponse> KeyFindings { get; set; } = [];
}

public class PerformanceAreaResponse
{
    public string Area { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public string? TimeFrame { get; set; }
    public List<DataHubStatResponse> Stats { get; set; } = [];
}

public class KeyFindingResponse
{
    public string Topic { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public List<DataHubStatResponse> Stats { get; set; } = [];
}

public class DataHubStatResponse
{
    public string Name { get; set; } = string.Empty;
    public string? ShortName { get; set; }
    public double? Value { get; set; }
    public double? Average { get; set; }
    public double? Min { get; set; }
    public double? Max { get; set; }
    public bool LowerIsBetter { get; set; }
}
