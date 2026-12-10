namespace FootballManager.Infrastructure.Settings;

public class InfrastructureSettings
{
    /// <summary>Where the MCPFM plugin inside the game listens (its BepInEx config sets the port).</summary>
    public required string GameBridgeBaseUrl { get; set; }

    /// <summary>
    /// Host header to send instead of the URL's. The plugin only answers requests addressed to localhost, so a
    /// container reaching it as host.docker.internal sets "localhost:5121" here.
    /// </summary>
    public string? GameBridgeHostHeader { get; set; }

    public int TimeoutSeconds { get; set; } = 60;

    /// <summary>
    /// Where the tactic logs of the matches watched being played are kept: the game keeps no record of the changes made
    /// during a match. The Docker container sets a folder on a volume, so they outlive it.
    /// </summary>
    public string TacticLogFolder { get; set; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MCPFM", "tactic-logs");
}
