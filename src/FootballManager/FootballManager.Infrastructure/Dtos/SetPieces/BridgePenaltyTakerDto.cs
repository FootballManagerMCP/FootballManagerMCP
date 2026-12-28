namespace FootballManager.Infrastructure.Dtos.SetPieces;

internal sealed class BridgePenaltyTakerDto
{
    /// <summary>The place in the order, from 0.</summary>
    public int? Index { get; set; }

    public BridgeReferenceDto? Player { get; set; }
}
