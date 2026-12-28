namespace FootballManager.Domain.SetPieces;

/// <summary>A run of the set piece wizard, or what it would answer.</summary>
public class SetPiecesEdit
{
    /// <summary>The routines were replaced. False for a dry run.</summary>
    public bool Applied { get; set; }

    public List<SetPieceAnswer> Answers { get; set; } = [];

    /// <summary>The questions a dry run leaves to the staff's recommendation.</summary>
    public List<SetPieceQuestion> LeftToStaff { get; set; } = [];

    /// <summary>The set pieces afterwards. Null for a dry run, and when the game was too busy to read them back.</summary>
    public TeamSetPieces? SetPieces { get; set; }
}
