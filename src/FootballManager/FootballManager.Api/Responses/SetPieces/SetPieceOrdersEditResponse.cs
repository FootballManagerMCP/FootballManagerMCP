using FootballManager.Api.Responses.Tactics.Editing;

namespace FootballManager.Api.Responses.SetPieces;

public class SetPieceOrdersEditResponse
{
    /// <summary>False for a dry run: nothing was written.</summary>
    public bool Applied { get; set; }

    public List<TacticEditStepResponse> Steps { get; set; } = [];

    /// <summary>What else the change does in the game.</summary>
    public List<string> Notes { get; set; } = [];
}
