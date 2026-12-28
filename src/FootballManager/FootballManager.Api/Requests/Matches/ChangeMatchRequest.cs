namespace FootballManager.Api.Requests.Matches;

/// <summary>What to change in the match being played, by key (get_tactic_options lists them). Anything left out stays.</summary>
public class ChangeMatchRequest
{
    public string? Mentality { get; set; }

    /// <summary>Team instruction key to option key.</summary>
    public Dictionary<string, string>? TeamInstructions { get; set; }

    public List<SubstitutionRequest>? Substitutions { get; set; }
}
