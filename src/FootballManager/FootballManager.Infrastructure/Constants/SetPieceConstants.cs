using FootballManager.Domain.SetPieces;

namespace FootballManager.Infrastructure.Constants;

// The active tactic's set pieces, and the wizard that draws them up. Every value here is an id of the game's: its texts
// are in the display language.
internal static class SetPieceConstants
{
    public const string SetPieces = TacticConstants.Tactic + ".SetPiece";
    public const string Wizard = TacticConstants.Tactic + ".SetPieceCreator";

    public const string HaveBeenCreated = "SetPiecesHaveBeenCreated";
    public const string RoutinesBy = "SetPieceResponsibilites.SetPieceTacticResponsibilityPerson.Name";
    public const string PlayersBy = "SetPieceResponsibilites.SetPiecePersonnelResponsibilityPerson.Name";
    public const string TakersBy = "SetPieceResponsibilites.SetPieceTakersResponsibilityPerson.Name";
    public const string PenaltyTakers = "SetPiecePenaltyTakersList";

    // The first routine for a set piece, by these contexts. Not SetPieceTakerDataForSide: its "side" is the takers' foot.
    public const string Routine = "CurrentSetPieceRoutine";
    public const string TypeContext = "SetPieceType";
    public const string ScenarioContext = "SetPieceScenario";
    public const string SideContext = "SetPiecePitchSide";

    // The orders. The takers' "side" is the foot they take it with: SideContext 0 is the left, 1 the right.
    public const string Takers = "SetPieceTakerDataForSide.SetPieceTakerList";
    public const string JobGroups = Routine + ".PrioritySetPieces";
    public const string JobGroupPlayerMove = "SelectedCategoryPlayerMove";
    public const string JobGroupContext = "SetPieceInstructionCategory";
    public const string InTheBox = Routine + ".InTheBoxList";
    public const string OutOfTheBox = Routine + ".OutTheBoxList";
    public const string CategoryJobs = "SetPieceCategoryInstructionList";
    public const string JobOptions = "SetPieceInstructionOptionsList";
    public const string JobChangedEvent = "EventFmxSetPieceInstrChanged";
    public const string AddLeftFooterEvent = "EventFmxAddSetPieceLeftFooter";
    public const string AddRightFooterEvent = "EventFmxAddSetPieceRightFooter";
    public const string RemoveTakerEvent = "EventFmxSetPieceTakerRemoveFromList";
    public const string TakerMoveEvent = "EventFmxSetPieceTakerMove";
    public const string JobGroupMoveEvent = "EventFmxSetPieceCategoryPriorityMove";
    public const string PenaltyTakerMoveEvent = "EventFmxSetPiecePenaltyCandidatesMove";

    // The "side" of a player being added, who has no foot's table yet.
    public const int NoSide = 2;

    public const int AttackingScenario = 1;
    public const int DefendingScenario = 2;
    public const int LeftSide = 0;
    public const int RightSide = 1;

    public static readonly IReadOnlyDictionary<SetPieceType, int> AttackingTypes = new Dictionary<SetPieceType, int>
    {
        [SetPieceType.Corner] = 0,
        [SetPieceType.DirectFreeKick] = 1,
        [SetPieceType.WideFreeKick] = 3,
        [SetPieceType.DeepFreeKick] = 4,
        [SetPieceType.DefensiveThirdThrowIn] = 6,
        [SetPieceType.MiddleThirdThrowIn] = 5,
        [SetPieceType.AttackingThirdThrowIn] = 2
    };

    // The three thirds' throw-ins all give the same defensive routine.
    public static readonly IReadOnlyDictionary<SetPieceType, int> DefendingTypes = new Dictionary<SetPieceType, int>
    {
        [SetPieceType.Corner] = 0,
        [SetPieceType.DirectFreeKick] = 1,
        [SetPieceType.WideFreeKick] = 3,
        [SetPieceType.DeepFreeKick] = 4,
        [SetPieceType.ThrowIn] = 2
    };

    /// <summary>The team's own throw-ins: a layout, without jobs.</summary>
    public static readonly IReadOnlyCollection<SetPieceType> WithoutJobs =
        [SetPieceType.DefensiveThirdThrowIn, SetPieceType.MiddleThirdThrowIn, SetPieceType.AttackingThirdThrowIn];

    // The wizard: Start (once ever), an answer per question, the last of which leaves it on its "creating" page, then
    // Complete, which that page sends and which replaces the routines. It keeps standing at its last question; its Back
    // button takes it to the first, to be answered again.
    public const string HasStarted = "HasSetPieceCreatorStarted";
    public const string HasFullTactic = "IsTacticSetUp";
    public const string Question = "CurrentOverallSubstepFromTotal";
    public const string IsLastQuestion = "IsFinalQuestion";
    public const string AnswerList = "AnswerList";
    public const string AnswerId = "AnswerID";
    public const string IsStaffPreference = "IsStaffPreference";
    public const string StartEvent = "EventFmxSetPieceCreatorStart";
    public const string BackEvent = "EventFmxSetPieceCreatorBackStep";
    public const string AnswerEvent = "EventFmxSetPieceCreatorNextStep";
    public const string CompleteEvent = "EventFmxSetPieceWizardCompletedTransition";

    /// <summary>
    /// The wizard's answers by AnswerID. The keys follow the image keys the game's own table gives each id
    /// (SetPiecesWizardDataCollection: "set-pieces-near-post-post"), which don't change with the language.
    /// </summary>
    public static readonly IReadOnlyDictionary<int, (SetPieceQuestion Question, string Key)> Answers =
        new Dictionary<int, (SetPieceQuestion Question, string Key)>
        {
            [NearPostDelivery] = (SetPieceQuestion.Delivery, "NearPost"),
            [CentralDelivery] = (SetPieceQuestion.Delivery, "Central"),
            [FarPostDelivery] = (SetPieceQuestion.Delivery, "FarPost"),
            [Inswinger] = (SetPieceQuestion.Cross, "Inswinger"),
            [Outswinger] = (SetPieceQuestion.Cross, "Outswinger"),
            [50] = (SetPieceQuestion.AttackingBalance, "GuardCounter"),
            [51] = (SetPieceQuestion.AttackingBalance, "Balanced"),
            [52] = (SetPieceQuestion.AttackingBalance, "StayHigh"),
            [10] = (SetPieceQuestion.Marking, "Zonal"),
            [11] = (SetPieceQuestion.Marking, "Hybrid"),
            [12] = (SetPieceQuestion.Marking, "Player"),
            [20] = (SetPieceQuestion.Posts, "None"),
            [21] = (SetPieceQuestion.Posts, "NearPost"),
            [22] = (SetPieceQuestion.Posts, "BothPosts"),
            [30] = (SetPieceQuestion.DefensiveBalance, "DefendBox"),
            [31] = (SetPieceQuestion.DefensiveBalance, "CounterAttack"),
            [32] = (SetPieceQuestion.DefensiveBalance, "Balanced")
        };

    /// <summary>What the attacking corner's SetPieceStrategy and SetPieceDeliveryType hold after these answers.</summary>
    public static readonly IReadOnlyDictionary<int, int> CornerValues = new Dictionary<int, int>
    {
        [NearPostDelivery] = 2,
        [CentralDelivery] = 5,
        [FarPostDelivery] = 3,
        [Inswinger] = 0,
        [Outswinger] = 1
    };

    private const int NearPostDelivery = 40;
    private const int CentralDelivery = 41;
    private const int FarPostDelivery = 42;
    private const int Inswinger = 60;
    private const int Outswinger = 61;
}
