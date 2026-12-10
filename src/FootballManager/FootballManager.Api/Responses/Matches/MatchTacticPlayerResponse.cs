namespace FootballManager.Api.Responses.Matches;

public class MatchTacticPlayerResponse
{
    public int PlayerId { get; set; }
    public string? Name { get; set; }

    /// <summary>FM's code, e.g. "DCL".</summary>
    public string? Position { get; set; }

    /// <summary>The role's key, as set_tactic takes it.</summary>
    public string? Role { get; set; }

    public string? OutOfPossessionPosition { get; set; }
    public string? OutOfPossessionRole { get; set; }
}
