using FootballManager.Domain.Continuing;
using FootballManager.Infrastructure.Clients;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace FootballManager.Tests;

public class ContinueBridgeClientTests
{
    // One answer for every read: the button, the date and the unread messages.
    [Theory]
    [InlineData("CanContinue", false, ContinueStep.Advance)]
    [InlineData("Messages", false, ContinueStep.OpenMessages)]
    [InlineData("NextUnreadMessage", false, ContinueStep.OpenMessages)]
    [InlineData("NeedAction", false, ContinueStep.AnswerMessage)]
    [InlineData("PressConference", false, ContinueStep.AnswerMessage)]
    [InlineData("Saving", false, ContinueStep.Wait)]
    [InlineData("CanContinue", true, ContinueStep.Wait)]
    [InlineData("Match", false, ContinueStep.GameScreen)]
    [InlineData("SubmitTeam", false, ContinueStep.GameScreen)]
    [InlineData("SomethingNew", false, ContinueStep.GameScreen)]
    public async Task Only_states_known_to_be_safe_are_ones_to_press(string state, bool processing, ContinueStep step)
    {
        var values = $$"""
            { "values": { "State": "{{state}}", "CurrentGameDate": "2026-07-14", "GameProcessing": {{(processing ? "true" : "false")}}, "NumberUnreadMessages": 3 } }
            """;

        var read = await Client(new EndpointHandler(new() { ["/get"] = values })).GetStateAsync();

        Assert.Equal(new ContinueState { Step = step, Key = state, Date = "2026-07-14", Unread = 3 }, read);
    }

    [Fact]
    public async Task Asking_whether_a_match_is_on_presses_nothing()
    {
        var game = new EndpointHandler(new() { ["/continue"] = """{ "pressed": false, "inMatch": true }""" });

        Assert.True(await Client(game).IsMatchOnScreenAsync());

        var request = Assert.Single(game.Requests);
        Assert.Equal((HttpMethod.Get, "?dryRun=true"), (request.Method, request.RequestUri!.Query));
    }

    [Fact]
    public async Task A_press_is_a_confirmed_write()
    {
        var game = new EndpointHandler(new() { ["/continue"] = """{ "pressed": true, "inMatch": false }""" });

        await Client(game).PressAsync();

        var request = Assert.Single(game.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Contains("confirm=true", request.RequestUri!.Query);
    }

    private static ContinueBridgeClient Client(HttpMessageHandler game)
    {
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(GameBridge.HttpClientName)
            .Returns(_ => new HttpClient(game, disposeHandler: false) { BaseAddress = new Uri("http://localhost:5121") });

        return new ContinueBridgeClient(new GameBridge(factory, NullLogger<GameBridge>.Instance));
    }
}
