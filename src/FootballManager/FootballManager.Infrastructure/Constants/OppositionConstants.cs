namespace FootballManager.Infrastructure.Constants;

// The opposition instructions screen: a table of the next opponent's expected eleven and one of positions, whose rows
// hold the instructions, and the dropdowns that set them on the tactic.
internal static class OppositionConstants
{
    public const string Players = TacticConstants.Tactic + ".NextOppositionInstructions.OppositionPredictedLineupInstructions";
    public const string Positions = TacticConstants.Tactic + ".NextOppositionInstructions.OppositionAllPositionsInstructions";

    public const string PlayerId = "player.UniqueId";
    public const string PlayerName = "player.Name";
    public const string Index = "Index";
    public const string Position = "Position";

    // The row's switch between instructions of the player's own and those of his position.
    public const string UsesOwnInstructions = "OppositionPlayerPersonalisedInstructionsUsed";

    public const string Marking = "OppositionPlayerMarking";
    public const string Pressing = "OppositionPlayerPressingTrigger";
    public const string Tackling = "OppositionPlayerTackling";
    public const string ShowOntoFoot = "OppositionPlayerShowOnToFoot";
    public const string OptionsSuffix = "Options";

    // The dropdowns' contexts, besides the player's place (TeamSelectionIndex): his position, and the rows selected in
    // the table, which a change goes to all at once. The table gives 0 when none is; without it the game doesn't answer.
    public const string PositionMask = "PositionMask";
    public const string SelectedRows = "SelectedObjectList";
    public const long NoSelectedRows = 0;

    /// <summary>The option that leaves an instruction unset.</summary>
    public const string None = "None";

    // The game's option values, whose labels are in its display language.
    public static readonly IReadOnlyDictionary<long, string> OnOff = new Dictionary<long, string>
    {
        [0] = None, [1] = "Never", [2] = "Always"
    };

    public static readonly IReadOnlyDictionary<long, string> Tackles = new Dictionary<long, string>
    {
        [0] = None, [1] = "Normal", [2] = "Easy", [3] = "Hard"
    };

    public static readonly IReadOnlyDictionary<long, string> Feet = new Dictionary<long, string>
    {
        [0] = None, [1] = "LeftFoot", [2] = "RightFoot", [3] = "WeakerFoot"
    };
}
