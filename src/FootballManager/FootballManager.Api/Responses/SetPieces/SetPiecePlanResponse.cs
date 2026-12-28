using FootballManager.Domain.SetPieces;

namespace FootballManager.Api.Responses.SetPieces;

public class SetPiecePlanResponse
{
    /// <summary>The side it's taken from; left out when both sides have the same plan.</summary>
    public PitchSide? Side { get; set; }

    public string? Taker { get; set; }
    public List<SetPieceJobResponse>? Jobs { get; set; }
}
