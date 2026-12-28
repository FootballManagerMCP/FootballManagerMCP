using FootballManager.Application.Exceptions;
using FootballManager.Domain.SetPieces;
using FootballManager.Infrastructure.Clients;
using FootballManager.Infrastructure.Mappings;
using Mapster;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace FootballManager.Tests;

public class SetPieceWizardTests
{
    private static readonly Dictionary<SetPieceQuestion, string> NoChoice = [];

    public SetPieceWizardTests()
    {
        new MappingConfig().Register(TypeAdapterConfig.GlobalSettings);
    }

    [Fact]
    public async Task A_first_run_starts_the_wizard_answers_each_question_and_completes_it()
    {
        var game = new SetPieceWizardHandler();

        await Client(game).RunWizardAsync(All("NearPost", "Outswinger", "GuardCounter", "Zonal", "None", "DefendBox"));

        Assert.Equal(["Start", "40", "61", "50", "10", "20", "30", "Complete"], game.Events);
    }

    // Once gone through, the wizard keeps standing at its last question; left halfway, at that one.
    [Theory]
    [InlineData(6)]
    [InlineData(3)]
    public async Task A_wizard_used_before_goes_back_to_its_first_question(int question)
    {
        var game = new SetPieceWizardHandler(question, started: true);

        await Client(game).RunWizardAsync(All("Central", "Inswinger", "StayHigh", "Player", "BothPosts", "CounterAttack"));

        Assert.Equal(
            [.. Enumerable.Repeat("Back", question - 1), "41", "60", "52", "12", "22", "31", "Complete"], game.Events);
    }

    [Fact]
    public async Task Questions_left_out_get_the_staffs_recommendation()
    {
        var game = new SetPieceWizardHandler();

        var answers = await Client(game).RunWizardAsync(new Dictionary<SetPieceQuestion, string> { [SetPieceQuestion.Marking] = "Zonal" });

        Assert.Equal(["Start", "42", "61", "52", "10", "22", "32", "Complete"], game.Events);
        Assert.Equal(
            [
                (SetPieceQuestion.Delivery, "FarPost", true), (SetPieceQuestion.Cross, "Outswinger", true),
                (SetPieceQuestion.AttackingBalance, "StayHigh", true), (SetPieceQuestion.Marking, "Zonal", false),
                (SetPieceQuestion.Posts, "BothPosts", true), (SetPieceQuestion.DefensiveBalance, "Balanced", true)
            ],
            answers.Select(answer => (answer.Question, answer.Answer, answer.IsRecommended == true)));
    }

    // Balanced and NearPost are each an answer to two questions.
    [Fact]
    public async Task The_same_key_goes_to_the_question_it_was_given_for()
    {
        var game = new SetPieceWizardHandler();

        await Client(game).RunWizardAsync(All("FarPost", "Inswinger", "Balanced", "Hybrid", "NearPost", "Balanced"));

        Assert.Equal(["Start", "42", "60", "51", "11", "21", "32", "Complete"], game.Events);
    }

    [Fact]
    public async Task Without_a_full_tactic_nothing_is_sent()
    {
        var game = new SetPieceWizardHandler(hasFullTactic: false);

        var refused = await Assert.ThrowsAsync<GameRejectedException>(() => Client(game).RunWizardAsync(NoChoice));

        Assert.Contains("set_tactic", refused.Message);
        Assert.Empty(game.Events);
    }

    // The wizard is left before its end, so the routines stay as they were.
    [Fact]
    public async Task Without_a_recommendation_a_question_left_out_stops_the_run()
    {
        var game = new SetPieceWizardHandler(recommends: false);

        var refused = await Assert.ThrowsAsync<GameRejectedException>(() => Client(game).RunWizardAsync(
            new Dictionary<SetPieceQuestion, string> { [SetPieceQuestion.Delivery] = "NearPost" }));

        Assert.Contains("Cross", refused.Message);
        Assert.DoesNotContain("Complete", game.Events);
    }

    [Fact]
    public async Task Corners_that_dont_show_the_answers_are_reported()
    {
        var game = new SetPieceWizardHandler(completes: false);

        var refused = await Assert.ThrowsAsync<GameRejectedException>(() => Client(game).RunWizardAsync(NoChoice));

        Assert.Contains("get_set_pieces", refused.Message);
    }

    private static Dictionary<SetPieceQuestion, string> All(
        string delivery, string cross, string attackingBalance, string marking, string posts, string defensiveBalance)
    {
        return new SetPieceChoices
        {
            Delivery = delivery, Cross = cross, AttackingBalance = attackingBalance, Marking = marking, Posts = posts,
            DefensiveBalance = defensiveBalance
        }.ByQuestion();
    }

    private static SetPiecesBridgeClient Client(HttpMessageHandler game)
    {
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(GameBridge.HttpClientName)
            .Returns(_ => new HttpClient(game, disposeHandler: false) { BaseAddress = new Uri("http://localhost:5121") });

        return new SetPiecesBridgeClient(new GameBridge(factory, NullLogger<GameBridge>.Instance));
    }
}
