using FootballManager.Domain.Matches.Playing;

namespace FootballManager.Infrastructure.Constants;

// Taking the user through their match: the match screen's record says what's being played and whether the clock runs,
// and the Continue button's state (ContinueConstants) what the game waits for in between.
internal static class MatchPlayConstants
{
    // What the match screen's play button shows.
    public const string IsPlaying = "IsPlaying";

    // True while the tactics screen is the one the game opened itself, for a player who can't go on; false for the user's own.
    public const string TacticsForcedOpen = "TacticsPanelForcedOpen";

    // The plugin's play button, and the event the last team question's yes raises, on the active tactic.
    public const string PlaybackEndpoint = "/match-playback";
    public const string TacticsScreenEndpoint = "/match-tactics-screen";
    public const string EventEndpoint = "/event";
    public const string SubmitEvent = "submit";

    // Match day, before the match screen: the team's screen, then the question whether to go with it.
    private static readonly HashSet<string> TeamStates = ["Tactics", MatchKeys.SubmitTeam];

    // While the clock runs the button stays at the state it had when the match loaded.
    private static readonly HashSet<string> MatchStates = ["MatchLoading", "Match"];

    // Before kick-off, between the periods and after the end, where Continue takes the match further. Any other state
    // on the match screen (choosing the penalty takers, say) is the user's to answer.
    private static readonly HashSet<string> BreakStates =
    [
        "TeamTalk", "TunnelInterview", "StepOntoThePitch", "WarmUp", "SecondHalf", "ExtraTime", "FullTimeTeamTalk",
        "FullTimeMatchReport", "PostMatchReaction", "LeaveMatch"
    ];

    // The periods (MatchStatePeriod) in which nothing is being played.
    private const string FullTime = "FullTime";
    private static readonly HashSet<string> StillPeriods = ["KickOff", "HalfTime", FullTime];

    /// <summary>Where the match stands, before the match screen is up.</summary>
    public static MatchStage StageOffScreen(string? state)
    {
        if (state is null)
        {
            return MatchStage.None;
        }

        return TeamStates.Contains(state) ? MatchStage.TeamSelection
            : state == "MatchLoading" ? MatchStage.Loading
            : MatchStage.None;
    }

    /// <summary>Where the match stands, on the match screen.</summary>
    public static MatchStage StageOnScreen(string? state, string? period, bool? isPlaying)
    {
        var isStill = period is null || StillPeriods.Contains(period);

        if (isPlaying == true && !isStill)
        {
            return MatchStage.Playing;
        }

        if (state is null || MatchStates.Contains(state))
        {
            return isStill ? MatchStage.Loading : MatchStage.Paused;
        }

        if (!BreakStates.Contains(state))
        {
            return MatchStage.GameScreen;
        }

        return period == FullTime ? MatchStage.FullTime : MatchStage.Break;
    }
}
