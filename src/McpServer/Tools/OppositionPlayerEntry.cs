using System.ComponentModel;

namespace McpServer.Tools;

[Description("A player of the next opponent and what to do about him. An instruction left out keeps its option; None clears it.")]
public sealed class OppositionPlayerEntry
{
    [Description("His FM id, as get_opposition_instructions lists it.")]
    public int PlayerId { get; set; }

    [Description("Always, Never or None.")]
    public string? TightMarking { get; set; }

    [Description("Whether the player nearest to him presses him: Always, Never or None.")]
    public string? TriggerPress { get; set; }

    [Description("Easy, Normal, Hard or None.")]
    public string? Tackling { get; set; }

    [Description("The foot to show him onto: LeftFoot, RightFoot, WeakerFoot or None.")]
    public string? ShowOntoFoot { get; set; }
}
