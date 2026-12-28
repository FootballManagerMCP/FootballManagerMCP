using System.ComponentModel;

namespace McpServer.Tools;

[Description("A player to take off and the substitute who comes on in his place.")]
public sealed class SubstitutionArgument
{
    [Description("The FM id of a player on the pitch, from get_live_match's players.")]
    public int PlayerOff { get; set; }

    [Description("The FM id of a substitute who hasn't played, from get_live_match's bench.")]
    public int PlayerOn { get; set; }
}
