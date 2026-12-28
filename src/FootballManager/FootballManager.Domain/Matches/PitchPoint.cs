namespace FootballManager.Domain.Matches;

/// <summary>A place on the pitch: X from the team's left touchline (0) to its right (100), Y from its own goal line (0) to the opponent's (100).</summary>
public class PitchPoint
{
    public int X { get; set; }
    public int Y { get; set; }
}
