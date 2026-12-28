namespace FootballManager.Domain.SetPieces;

/// <summary>Who takes a set piece from one side, and what the others do.</summary>
public class SetPiecePlan
{
    /// <summary>Null when it holds for both sides.</summary>
    public PitchSide? Side { get; set; }

    /// <summary>Null when defending.</summary>
    public string? Taker { get; set; }

    public List<SetPieceJob> Jobs { get; set; } = [];
}
