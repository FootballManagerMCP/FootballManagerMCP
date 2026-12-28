using FootballManager.Domain.SetPieces;

namespace FootballManager.Api.Responses.SetPieces;

public class SetPiecesEditResponse
{
    /// <summary>The routines were replaced. False for a dry run.</summary>
    public bool Applied { get; set; }

    public List<SetPieceAnswerResponse> Answers { get; set; } = [];

    /// <summary>The questions that would get the staff's recommendation.</summary>
    public List<SetPieceQuestion>? LeftToStaff { get; set; }

    /// <summary>The set pieces afterwards. Left out of a dry run, and when the game was too busy to read them back.</summary>
    public TeamSetPiecesResponse? SetPieces { get; set; }
}
