using FootballManager.Api.Responses.Tactics.Editing;

namespace FootballManager.Api.Responses.Matches;

public class MatchEditResponse
{
    public string? Opponent { get; set; }

    /// <summary>The match clock when the change was planned, e.g. "63:12".</summary>
    public string? Clock { get; set; }

    /// <summary>The game's key for the part of the match, e.g. "SecondHalf".</summary>
    public string? Period { get; set; }

    /// <summary>False for a dry run: nothing was written.</summary>
    public bool Applied { get; set; }

    public List<TacticEditStepResponse> Steps { get; set; } = [];
    public List<string> Notes { get; set; } = [];
}
