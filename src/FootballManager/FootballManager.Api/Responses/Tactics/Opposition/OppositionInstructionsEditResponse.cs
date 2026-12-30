using FootballManager.Api.Responses.Tactics.Editing;

namespace FootballManager.Api.Responses.Tactics.Opposition;

public class OppositionInstructionsEditResponse
{
    /// <summary>False for a dry run: nothing was written.</summary>
    public bool Applied { get; set; }

    public List<TacticEditStepResponse> Steps { get; set; } = [];
}
