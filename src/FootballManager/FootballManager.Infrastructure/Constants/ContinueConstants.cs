using FootballManager.Domain.Continuing;

namespace FootballManager.Infrastructure.Constants;

// The game's Continue button: a root of its own, whose State is a key of the game's enum
// FM.UI.ContinueManagerModule+ContinueFlowState (the button's label is in the display language).
internal static class ContinueConstants
{
    public const string Root = "continue";
    public const string State = "State";

    // The plugin's endpoints: the button (a dry run says whether the match screen is up), and the save open.
    public const string PressEndpoint = "/continue";
    public const string MatchCheck = PressEndpoint + "?dryRun=true";
    public const string Session = "/session";

    // A press conference is a message to answer too: going, or sending a member of staff.
    private static readonly Dictionary<string, ContinueStep> Steps = new()
    {
        ["CanContinue"] = ContinueStep.Advance,
        ["Messages"] = ContinueStep.OpenMessages,
        ["NextUnreadMessage"] = ContinueStep.OpenMessages,
        ["NeedAction"] = ContinueStep.AnswerMessage,
        ["PressConference"] = ContinueStep.AnswerMessage,
        ["Processing"] = ContinueStep.Wait,
        ["Saving"] = ContinueStep.Wait,
        ["Waiting"] = ContinueStep.Wait,
        ["Disabled"] = ContinueStep.Wait,
        ["MatchLoading"] = ContinueStep.Wait
    };

    /// <summary>What the button does in a state. Any state not known to be safe to press counts as a screen of the game.</summary>
    public static ContinueStep StepOf(string? state, bool? isProcessing)
    {
        return isProcessing == true || state is null ? ContinueStep.Wait : Steps.GetValueOrDefault(state, ContinueStep.GameScreen);
    }
}
