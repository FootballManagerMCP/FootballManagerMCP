namespace FootballManager.Api.Responses.Teams;

public class GoalAnalysisResponse
{
    public int TeamId { get; set; }
    public string TeamName { get; set; } = string.Empty;
    public GoalPatternResponse Scoring { get; set; } = new();
    public GoalPatternResponse Conceding { get; set; } = new();
    public List<SetPieceNoteResponse> SetPieces { get; set; } = [];
}

public class GoalPatternResponse
{
    public Dictionary<string, int> ByMinute { get; set; } = [];
    public Dictionary<string, int> ByShotLocation { get; set; } = [];
    public Dictionary<string, int> ByShotType { get; set; } = [];
    public Dictionary<string, int> ByScorerPosition { get; set; } = [];
    public Dictionary<string, int> AssistsByLocation { get; set; } = [];
    public Dictionary<string, int> AssistsByType { get; set; } = [];
    public List<string> Notes { get; set; } = [];
}

public class SetPieceNoteResponse
{
    public string Topic { get; set; } = string.Empty;
    public string Note { get; set; } = string.Empty;
}
