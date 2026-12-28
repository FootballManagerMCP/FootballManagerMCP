using FootballManager.Domain.SetPieces;

namespace FootballManager.Api.Responses.SetPieces;

public class SetPieceRoutineResponse
{
    public SetPieceType Type { get; set; }

    /// <summary>How many routines the team alternates between, when it has more than the one given here.</summary>
    public int? Routines { get; set; }

    /// <summary>Where the ball goes, in the game's words.</summary>
    public string? Strategy { get; set; }

    /// <summary>Which way it bends, in the game's words.</summary>
    public string? Delivery { get; set; }

    /// <summary>A throw-in's layout, in the game's words.</summary>
    public string? Layout { get; set; }

    public List<SetPiecePlanResponse> Plans { get; set; } = [];
}
