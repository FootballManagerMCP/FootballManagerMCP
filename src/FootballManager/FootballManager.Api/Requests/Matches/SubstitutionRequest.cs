namespace FootballManager.Api.Requests.Matches;

public class SubstitutionRequest
{
    /// <summary>The FM id of the player to take off, on the pitch now.</summary>
    public int PlayerOff { get; set; }

    /// <summary>The FM id of the substitute to bring on.</summary>
    public int PlayerOn { get; set; }
}
