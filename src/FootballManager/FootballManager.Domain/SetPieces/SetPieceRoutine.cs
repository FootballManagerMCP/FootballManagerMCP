namespace FootballManager.Domain.SetPieces;

/// <summary>The routine for one set piece, attacking or defending. Texts are the game's, in its display language.</summary>
public class SetPieceRoutine
{
    public SetPieceType Type { get; set; }

    /// <summary>How many routines the team alternates between; this is the first.</summary>
    public int Routines { get; set; }

    /// <summary>Where the ball goes. Null when the game has none, as for a throw-in.</summary>
    public string? Strategy { get; set; }

    /// <summary>Which way it bends.</summary>
    public string? Delivery { get; set; }

    /// <summary>A throw-in's routine, which has no jobs: "short throw", "keep the ball".</summary>
    public string? Layout { get; set; }

    /// <summary>One plan per side it's taken from, or a single one when both sides have the same.</summary>
    public List<SetPiecePlan> Plans { get; set; } = [];
}
