namespace FootballManager.Api.Responses.Tactics.Opposition;

public class OppositionInstructionsResponse
{
    /// <summary>The eleven the next opponent is expected to start; empty without a next match.</summary>
    public List<OppositionPlayerResponse> Players { get; set; } = [];

    public List<OppositionPositionResponse> Positions { get; set; } = [];
}
