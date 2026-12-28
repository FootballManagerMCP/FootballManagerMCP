namespace FootballManager.Domain.SetPieces;

/// <summary>The user's team's set pieces, which all its tactic slots share.</summary>
public class TeamSetPieces
{
    /// <summary>False until the game's set piece wizard has been run once.</summary>
    public bool HaveBeenCreated { get; set; }

    /// <summary>Who draws up the routines: the user, or the member of staff they left it to.</summary>
    public string? RoutinesBy { get; set; }

    /// <summary>Who picks the player for each job.</summary>
    public string? PlayersBy { get; set; }

    /// <summary>Who picks the takers.</summary>
    public string? TakersBy { get; set; }

    public List<SetPieceRoutine> Attacking { get; set; } = [];

    public List<SetPieceRoutine> Defending { get; set; } = [];

    /// <summary>In order, first choice first.</summary>
    public List<string> PenaltyTakers { get; set; } = [];
}
