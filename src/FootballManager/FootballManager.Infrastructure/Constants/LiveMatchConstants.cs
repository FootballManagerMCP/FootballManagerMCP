namespace FootballManager.Infrastructure.Constants;

// The match being played, as the match screen holds it: the game puts a "Match" root binding up while the user's match
// is on and takes it down once the user leaves the match screen, so the record being there is what says a match is on.
// It says when and in what it's played and who plays.
internal static class LiveMatchConstants
{
    public const string Root = "Match";

    // Read on the match first: when and in what, who plays, the clock and the score.
    public static readonly string[] MatchOnProperties =
    [
        MatchConstants.Date, MatchConstants.Competition, MatchConstants.HomeTeamId, MatchConstants.HomeTeamName,
        MatchConstants.AwayTeamId, MatchConstants.AwayTeamName, Clock, Period, HomeScore, AwayScore
    ];

    // The tactic the match is being played with (a MatchTactic record): the game copies the active slot into it at
    // kick-off, and changes made during the match go there, never to the slot. It's the user's tactic: asked for either
    // side (isHomeTeam), it answers the same. It holds what the slot holds, read the same way: mentality, formations, team instructions, and the lineup by
    // selection index (the eleven, then the substitutes). A substitute who has come on keeps his index among the
    // substitutes with the position of the player he replaced; one who has gone off keeps his with no position (0).
    public const string Tactic = "Tactic";
    public const int LastSelectionIndex = 22;

    // The clock as the match screen shows it ("49:25"), the period as the game's own key ("SecondHalf"), and the score:
    // the fixture's own lags behind during the match.
    public const string Clock = "MatchTime";
    public const string Period = "MatchStatePeriod";
    public const string HomeScore = "MatchHomeScore";
    public const string AwayScore = "MatchAwayScore";

    // The momentum graph, with the game's one-line summary of who's on top.
    public const string Momentum = "MatchMomentum";

    // The touchline feedback the assistant and the analysts give during the match, with the change they suggest.
    public const string Feedback = "MatchDugoutTimelineEvents";

    public static readonly string[] MatchProperties = [Clock, Period, HomeScore, AwayScore, Momentum, Feedback];

    // A side's players, read as a list of the match (context isHomeTeam), named as the match names them.
    public static readonly string[] PlayerProperties =
    [
        MatchConstants.PlayerStatsName, MatchConstants.PlayerStatsId, "PlayerTeamSelectionIndex", "IncidentType",
        "MatchTime", "YellowCardedInMatch", "RedCardedInMatch", "TotalRating", "Goals", "Assists", "ExpectedGoals",
        "ExpectedAssists", "TotalShots", "ShotsOnTarget", "KeyPasses", "ClearCutChances", "ChancesCreated",
        "PassAttempts", "PassCompletionPercentage", "ProgressivePasses", "DribblesMade", "CrossAttempts",
        "CrossesCompleted", "TackleAttempts", "TackleCompleted", "Interceptions", "PossessionWon", "PossessionLost",
        "AerialDuelsAttempted", "AerialDuelsCompleted", "TotalSaves", "DistanceRan"
    ];

    // Both sides' players named for the match, starters and substitutes, each with his match record ("player"): his
    // condition as the match goes, and whether he was named among the substitutes. His club tells the sides apart.
    public const string MatchPlayers = "MatchPlayers";
    public const string MatchPlayerName = "player.Player.Name";
    public const string MatchPlayerClubId = "player.Player.Club.UniqueId";
    public const string MatchPlayerIsSub = "player.IsSub";
    public const string MatchPlayerCondition = "player.Condition";

    public static readonly string[] MatchPlayerProperties =
    [
        GameConstants.UniqueId, MatchPlayerName, MatchPlayerClubId, MatchPlayerIsSub, MatchPlayerCondition,
        MatchPlayerCameOn, MatchPlayerCameOff, MatchPlayerInjury
    ];

    public static readonly string[] MatchPlayerInjuryProperties = [GameConstants.UniqueId, MatchPlayerClubId, MatchPlayerInjury];

    // Whether he was hurt in the match: 0 for unhurt, 1 seen for a knock with the player asking to come off. The person's own
    // record says nothing of it before the match is over.
    public const string MatchPlayerInjury = "player.MatchInjuryType";

    // His minutes on and off as the match record keeps them, 0 for none.
    public const string MatchPlayerCameOn = "player.CameOnMinute";
    public const string MatchPlayerCameOff = "player.CameOffMinute";

    // The match's incidents (context ShowAllEventTypes). The match numbers them otherwise than its fixture does once
    // played (MatchConstants), and lists bookings too, as seen during live matches: a goal (the assister as the second
    // player), an own goal, a penalty scored, a booking, a shoot-out penalty scored or missed. A red card wasn't seen;
    // the player's line flags it.
    public static readonly string[] IncidentProperties =
    [
        MatchConstants.IncidentType, MatchConstants.IncidentSide, MatchConstants.IncidentMinute,
        MatchConstants.IncidentPlayerName, MatchConstants.IncidentSecondPlayerName
    ];

    public const int GoalIncident = 1;
    public const int OwnGoalIncident = 2;
    public const int PenaltyGoalIncident = 3;
    public const int BookingIncident = 38;
    public const int ShootoutScoredIncident = 7;
    public const int ShootoutMissedIncident = 8;
}
