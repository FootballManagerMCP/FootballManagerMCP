namespace FootballManager.Domain.SetPieces;

/// <summary>An answer to one of the wizard's questions.</summary>
public class SetPieceAnswer
{
    public SetPieceQuestion Question { get; set; }

    public required string Answer { get; set; }

    /// <summary>The staff recommend it. Null before the wizard is run: only its questions say.</summary>
    public bool? IsRecommended { get; set; }
}
