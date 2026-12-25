namespace FootballManager.Api.Responses.Matches;

/// <summary>Passes from one player to another, by squad number.</summary>
public class PassLinkResponse
{
    public int From { get; set; }
    public int To { get; set; }

    /// <summary>0 for the weakest link the team's pass map shows, 100 for its strongest: the game gives no pass count.</summary>
    public int Strength { get; set; }
}
