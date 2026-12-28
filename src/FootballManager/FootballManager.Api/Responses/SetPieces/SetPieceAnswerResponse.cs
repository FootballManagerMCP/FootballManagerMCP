using FootballManager.Domain.SetPieces;

namespace FootballManager.Api.Responses.SetPieces;

public class SetPieceAnswerResponse
{
    public SetPieceQuestion Question { get; set; }
    public string Answer { get; set; } = string.Empty;

    /// <summary>The staff recommend it. Only known once the wizard is run.</summary>
    public bool? IsRecommended { get; set; }
}
