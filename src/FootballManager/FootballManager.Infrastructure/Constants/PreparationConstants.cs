namespace FootballManager.Infrastructure.Constants;

// What the game's opposition report and Data Hub read on a team, and the game's state.
internal static class PreparationConstants
{
    // The team's formation analysis (Data Hub): FormationsUsed and FormationsFaced, each with InPossessionFormations
    // and OutPossessionFormations. Needs no context.
    public const string ExpectedFormations = "ExpectedFormations";

    // The line-up the opposition report expects (context TeamRequestingReport, the user's team; InPossession picks
    // the phase the roles are for). Not ExpectedTactic, which ignores InPossession and always gives the roles in
    // possession.
    public const string ExpectedTactic = "TeamReportExpectedTactic";
    public const string ExpectedPlayers = ExpectedTactic + ".Players";
    public const string ExpectedPlayer = "player";
    public const string TeamRequestingReport = "TeamRequestingReport";

    // On the game root.
    public const string CurrentGameDate = "CurrentGameDate";
    public const string GameProcessing = "GameProcessing";

    // On the user's manager: the club they manage, missing when no save is open.
    public const string ClubName = "Club.Name";

    // The team report's goal analysis (context human, which the plugin passes by default).
    public const string GoalsScored = "GoalAnalysisScoring";
    public const string GoalsConceded = "GoalAnalysisConceding";
    public const string AssistsScored = "AssistAnalysisScoring";
    public const string AssistsConceded = "AssistAnalysisConceding";
    public const string ScorerPositions = "AnalysisScoringPositions";
    public const string ConcederPositions = "AnalysisConcedingPositions";

    // The team report's set-piece analysis (contexts human and team; Boolean false words it about the team, not "we").
    public const string SetPieceAnalysis = "SetPieceAnalysis";
    public const string SetPieceAboutUs = "Boolean";

    // A player's Medical Centre figures.
    public const string Condition = "Condition";
    public const string ConditionLabel = "ConditionString";
    public const string Sharpness = "Sharpness";
    public const string SharpnessLabel = "SharpnessStatusDescription";
    public const string Fatigue = "Fatigue";
    public const string MatchLoad = "MatchLoadDescription";
    public const string InjuryRisk = "OverallInjuryRisk";
    public const string InjuryRiskReason = "InjuryRiskFactorReason";
    public const string InjuryRiskNote = "InjuryRiskOverview";
    public const string IsInjured = "IsInjured";
    public const string CurrentInjury = "CurrentInjury";
    public const string InjuryIsRecurring = "CurrentInjuryIsRecurring";

    public static readonly string[] FitnessPaths =
    [
        GameConstants.UniqueId, GameConstants.Name, Condition, ConditionLabel, Sharpness, SharpnessLabel, Fatigue, MatchLoad,
        InjuryRisk, InjuryRiskReason, InjuryRiskNote, IsInjured, CurrentInjury, InjuryIsRecurring
    ];
}
