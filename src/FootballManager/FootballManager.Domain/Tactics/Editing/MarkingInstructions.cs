namespace FootballManager.Domain.Tactics.Editing;

/// <summary>The player instructions that need a target: whom to mark.</summary>
public static class MarkingInstructions
{
    /// <summary>The instructions' group.</summary>
    public const string Group = "MarkingTarget";

    public const string Position = "MarkSpecificPosition";
    public const string Player = "MarkSpecificPlayer";

    public static bool NeedsTarget(string? instruction)
    {
        return instruction is Position or Player;
    }
}
