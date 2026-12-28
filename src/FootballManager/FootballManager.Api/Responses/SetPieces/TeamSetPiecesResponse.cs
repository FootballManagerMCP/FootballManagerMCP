namespace FootballManager.Api.Responses.SetPieces;

public class TeamSetPiecesResponse
{
    /// <summary>False until the game's set piece wizard has been run once: there are no routines yet.</summary>
    public bool HaveBeenCreated { get; set; }

    /// <summary>Who draws up the routines, who picks the player for each job, and who picks the takers.</summary>
    public string? RoutinesBy { get; set; }

    public string? PlayersBy { get; set; }
    public string? TakersBy { get; set; }
    public List<SetPieceRoutineResponse> Attacking { get; set; } = [];
    public List<SetPieceRoutineResponse> Defending { get; set; } = [];

    /// <summary>First choice first.</summary>
    public List<string>? PenaltyTakers { get; set; }
}
