using System.Text.Json;
using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Domain.SetPieces;
using FootballManager.Infrastructure.Constants;
using FootballManager.Infrastructure.Dtos.SetPieces;
using FootballManager.Infrastructure.Mappings;
using Mapster;

namespace FootballManager.Infrastructure.Clients;

// The team's set pieces through the plugin: read as the set piece screen shows them, and drawn up by the game's own
// wizard, whose buttons send the events used here.
internal sealed class SetPiecesBridgeClient(GameBridge bridge) : ISetPiecesGameClient
{
    // A step of the wizard shows a few frames after its event.
    private static readonly TimeSpan StepTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan StepPoll = TimeSpan.FromMilliseconds(100);

    public IReadOnlyDictionary<SetPieceQuestion, List<string>> Answers { get; } = SetPieceConstants.Answers.Values
        .GroupBy(answer => answer.Question)
        .ToDictionary(group => group.Key, group => group.Select(answer => answer.Key).ToList());

    public async Task<TeamSetPieces> GetSetPiecesAsync(CancellationToken cancellationToken = default)
    {
        // The user's current team's set pieces: make sure it's theirs (reading another team can switch it).
        await OwnTeam.RestoreAsync(bridge);

        var summary = bridge.GetRecordAnsweredAsync<BridgeSetPiecesDto>(
            On(SetPieceConstants.SetPieces).Props([
                SetPieceConstants.HaveBeenCreated, SetPieceConstants.RoutinesBy, SetPieceConstants.PlayersBy,
                SetPieceConstants.TakersBy, SetPieceConstants.PenaltyTakers
            ]),
            cancellationToken);
        var squad = bridge.GetSquadAsync<BridgeSquadNameDto>([GameConstants.Name], cancellationToken);
        var attacking = Task.WhenAll(SetPieceConstants.AttackingTypes.Select(type => AttackingAsync(type.Key, type.Value, cancellationToken)));
        var defending = Task.WhenAll(SetPieceConstants.DefendingTypes.Select(type => DefendingAsync(type.Key, type.Value, cancellationToken)));

        await Task.WhenAll(summary, squad, attacking, defending);

        // Routines name their players by database index.
        var names = (await squad).Items
            .Where(player => player.Source?.Index is not null && player.Values.Name is not null)
            .GroupBy(player => player.Source!.Index!.Value)
            .ToDictionary(group => group.Key, group => group.First().Values.Name!);

        var setPieces = Naming((await summary).Values, names).AdaptToType<TeamSetPieces>();
        setPieces.Attacking = Routines(await attacking, names);
        setPieces.Defending = Routines(await defending, names);
        return setPieces;
    }

    public async Task<List<SetPieceAnswer>> RunWizardAsync(
        IReadOnlyDictionary<SetPieceQuestion, string> choices, CancellationToken cancellationToken = default)
    {
        await OwnTeam.RestoreAsync(bridge);

        var wizard = await OpenAsync(cancellationToken);
        var given = new List<BridgeWizardAnswerDto>();

        while (true)
        {
            var answer = Pick(wizard, choices);

            await SendAsync(
                SetPieceConstants.AnswerEvent,
                ("field", $"Data:@{SetPieceConstants.AnswerList}[{SetPieceConstants.AnswerId}={answer.Id}]"), cancellationToken);
            given.Add(answer);

            if (wizard.IsLastQuestion == true)
            {
                break;
            }

            var question = wizard.Question;
            wizard = await WaitAsync(
                now => now.Question > question, $"The game's set piece wizard stayed at its question {question}.", cancellationToken);
        }

        await SendAsync(SetPieceConstants.CompleteEvent, ("field", "Data:true"), cancellationToken);
        await EnsureCreatedAsync(given, cancellationToken);
        return given.Adapt<List<SetPieceAnswer>>();
    }

    // The wizard at its first question, whether it was never started, left halfway or gone through before. Nothing
    // changes in the routines before it's completed.
    private async Task<BridgeWizardDto> OpenAsync(CancellationToken cancellationToken)
    {
        var wizard = await WizardAsync(cancellationToken);

        if (wizard.HasFullTactic == false)
        {
            throw new GameRejectedException("Set pieces need a tactic with a full starting eleven: set them with set_tactic first.");
        }

        while (wizard.Question > 1)
        {
            var question = wizard.Question;
            await SendAsync(SetPieceConstants.BackEvent, ("data", "null"), cancellationToken);
            wizard = await WaitAsync(
                now => now.Question < question, $"The game's set piece wizard didn't go back from its question {question}.", cancellationToken);
        }

        if (wizard.HasStarted != true)
        {
            await SendAsync(SetPieceConstants.StartEvent, ("data", "null"), cancellationToken);
            wizard = await WaitAsync(now => now.HasStarted == true, "The game's set piece wizard didn't start.", cancellationToken);
        }

        return wizard;
    }

    // The answer asked for, else the one the staff recommend.
    private static BridgeWizardAnswerDto Pick(BridgeWizardDto wizard, IReadOnlyDictionary<SetPieceQuestion, string> choices)
    {
        var offered = (wizard.Answers ?? []).Where(answer => SetPieceConstants.Answers.ContainsKey(answer.Id)).ToList();

        if (offered.Count == 0)
        {
            throw new GameRejectedException("The game's set piece wizard asks something this version of MCPFM doesn't know. Nothing was changed.");
        }

        var question = SetPieceConstants.Answers[offered[0].Id].Question;

        if (choices.TryGetValue(question, out var key))
        {
            return offered.FirstOrDefault(answer => SetPieceConstants.Answers[answer.Id].Key == key)
                ?? throw new GameRejectedException($"The game doesn't offer {key} for {question} now. Nothing was changed.");
        }

        return offered.FirstOrDefault(answer => answer.IsStaffPreference)
            ?? throw new GameRejectedException($"The staff recommend nothing for {question}: choose an answer. Nothing was changed.");
    }

    // The wizard doesn't say when it's done: the attacking corner shows two of its answers.
    private async Task EnsureCreatedAsync(List<BridgeWizardAnswerDto> given, CancellationToken cancellationToken)
    {
        var strategy = CornerValue(given, SetPieceQuestion.Delivery);
        var delivery = CornerValue(given, SetPieceQuestion.Cross);
        var deadline = DateTime.UtcNow + StepTimeout;

        while (true)
        {
            var corner = await RoutineAsync(
                SetPieceConstants.AttackingTypes[SetPieceType.Corner], SetPieceConstants.AttackingScenario, SetPieceConstants.LeftSide,
                cancellationToken);

            if (corner?.Strategy == strategy && corner?.Delivery == delivery)
            {
                return;
            }

            if (DateTime.UtcNow > deadline)
            {
                throw new GameRejectedException(
                    "The game took every answer, but its corners don't show them. Check the set pieces with get_set_pieces.");
            }

            await Task.Delay(StepPoll, cancellationToken);
        }
    }

    private static int? CornerValue(List<BridgeWizardAnswerDto> given, SetPieceQuestion question)
    {
        return given
            .Where(answer => SetPieceConstants.Answers[answer.Id].Question == question)
            .Select(answer => (int?)SetPieceConstants.CornerValues[answer.Id])
            .FirstOrDefault();
    }

    private async Task<BridgeWizardDto> WaitAsync(Func<BridgeWizardDto, bool> done, string failure, CancellationToken cancellationToken)
    {
        var deadline = DateTime.UtcNow + StepTimeout;

        while (true)
        {
            var wizard = await WizardAsync(cancellationToken);

            if (done(wizard))
            {
                return wizard;
            }

            if (DateTime.UtcNow > deadline)
            {
                throw new GameRejectedException($"{failure} Nothing was changed.");
            }

            await Task.Delay(StepPoll, cancellationToken);
        }
    }

    private async Task<BridgeWizardDto> WizardAsync(CancellationToken cancellationToken)
    {
        return (await bridge.GetRecordAsync<BridgeWizardDto>(
            On(SetPieceConstants.Wizard).Props([
                SetPieceConstants.HasStarted, SetPieceConstants.HasFullTactic, SetPieceConstants.Question,
                SetPieceConstants.IsLastQuestion, SetPieceConstants.AnswerList
            ]),
            cancellationToken)).Values;
    }

    private Task SendAsync(string wizardEvent, (string Name, string Value) data, CancellationToken cancellationToken)
    {
        return bridge.WriteAsync<JsonElement>(
            On(SetPieceConstants.Wizard).ToWrite("/native", ("event", wizardEvent), data, ("template", "none")), cancellationToken);
    }

    private async Task<(SetPieceType Type, BridgeRoutineDto?[] Sides)> AttackingAsync(
        SetPieceType type, int id, CancellationToken cancellationToken)
    {
        return (type, await Task.WhenAll(
            RoutineAsync(id, SetPieceConstants.AttackingScenario, SetPieceConstants.LeftSide, cancellationToken),
            RoutineAsync(id, SetPieceConstants.AttackingScenario, SetPieceConstants.RightSide, cancellationToken)));
    }

    // Defending is the same on both sides.
    private async Task<(SetPieceType Type, BridgeRoutineDto?[] Sides)> DefendingAsync(
        SetPieceType type, int id, CancellationToken cancellationToken)
    {
        return (type, [await RoutineAsync(id, SetPieceConstants.DefendingScenario, SetPieceConstants.LeftSide, cancellationToken)]);
    }

    private async Task<BridgeRoutineDto?> RoutineAsync(int type, int scenario, int side, CancellationToken cancellationToken)
    {
        return (await bridge.GetRecordAsync<BridgeRoutineValuesDto>(
            On(SetPieceConstants.SetPieces)
                .Context(SetPieceConstants.TypeContext, type)
                .Context(SetPieceConstants.ScenarioContext, scenario)
                .Context(SetPieceConstants.SideContext, side)
                .Props([SetPieceConstants.Routine]),
            cancellationToken)).Values.Routine;
    }

    // Set pieces without a routine are left out.
    private static List<SetPieceRoutine> Routines(
        IEnumerable<(SetPieceType Type, BridgeRoutineDto?[] Sides)> read, Dictionary<int, string> names)
    {
        var routines = new List<SetPieceRoutine>();

        foreach (var (type, sides) in read)
        {
            if (sides is not [{ Count: > 0 } left, ..])
            {
                continue;
            }

            var routine = Naming(left, names).AdaptToType<SetPieceRoutine>();
            routine.Type = type;
            routine.Plans = Plans(left, sides.ElementAtOrDefault(1), names);
            routines.Add(routine);
        }

        return routines;
    }

    // The jobs only differ from one side to the other because the taker does.
    private static List<SetPiecePlan> Plans(BridgeRoutineDto left, BridgeRoutineDto? right, Dictionary<int, string> names)
    {
        var leftPlan = Naming(left, names).AdaptToType<SetPiecePlan>();

        if (right is null || right.Taker?.Index == left.Taker?.Index)
        {
            return [leftPlan];
        }

        var rightPlan = Naming(right, names).AdaptToType<SetPiecePlan>();
        leftPlan.Side = PitchSide.Left;
        rightPlan.Side = PitchSide.Right;
        return [leftPlan, rightPlan];
    }

    private static ITypeAdapterBuilder<TRead> Naming<TRead>(TRead read, Dictionary<int, string> names)
    {
        return read.BuildAdapter().AddParameters(MappingConfig.PlayerNamesParameter, names);
    }

    // The set piece screen passes the manager and team with everything it reads and sends.
    private static BridgeQuery On(string path)
    {
        return BridgeQuery.FromHuman().Base(path).Context(TacticConstants.TacticFlag, true).WithHumanAndTeam();
    }
}
