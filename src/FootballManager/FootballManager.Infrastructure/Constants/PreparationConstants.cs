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
}
