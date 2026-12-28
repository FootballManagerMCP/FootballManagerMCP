using System.Text.Json;
using System.Web;
using FootballManager.Application.Exceptions;
using FootballManager.Infrastructure.Clients;
using FootballManager.Infrastructure.Constants;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace FootballManager.Tests;

public class MatchEditorBridgeClientTests
{
    [Theory]
    [InlineData("HigherTempo", "1")]
    [InlineData("MuchHigherTempo", "1,1")]
    [InlineData("LowerTempo", "-1")]
    public async Task An_instruction_is_stepped_to_the_option_asked_for(string option, string steps)
    {
        var game = new MatchInstructionHandler([1, 2, 3, 4], held: 2);

        var outcome = await Client(game).SetTeamInstructionAsync("Tempo", option);

        Assert.Equal(("StandardTempo", option), (outcome.Before, outcome.After));
        Assert.Equal(steps, string.Join(',', game.Steps));
    }

    // The order the screen lists the options in needn't be the one the game steps through.
    [Fact]
    public async Task A_step_that_leads_away_turns_round()
    {
        var game = new MatchInstructionHandler([4, 3, 2, 1], held: 2);

        var outcome = await Client(game).SetTeamInstructionAsync("Tempo", "MuchHigherTempo");

        Assert.Equal("MuchHigherTempo", outcome.After);
        Assert.Equal("1,-1,-1,-1", string.Join(',', game.Steps));
    }

    // The option isn't among those the match steps through: it's left as it was, not a step away.
    [Fact]
    public async Task An_option_never_reached_leaves_the_instruction_as_it_was()
    {
        var game = new MatchInstructionHandler([1, 2, 3], held: 3);

        var outcome = await Client(game).SetTeamInstructionAsync("Tempo", "MuchHigherTempo");

        Assert.Equal(("HigherTempo", "HigherTempo"), (outcome.Before, outcome.After));
        Assert.Equal("1,-1,1", string.Join(',', game.Steps));
    }

    [Fact]
    public async Task An_option_the_instruction_doesnt_have_is_refused_before_any_step()
    {
        var game = new MatchInstructionHandler([1, 2, 3, 4], held: 2);

        await Assert.ThrowsAsync<GameRejectedException>(() => Client(game).SetTeamInstructionAsync("Tempo", "Fast"));
        Assert.Empty(game.Steps);
    }

    [Fact]
    public async Task Substitutions_go_in_one_write_paired_in_order()
    {
        var game = new RecordingHandler();

        await Client(game).SubstituteAsync([(7, 12), (10, 11)]);

        var request = Assert.Single(game.Requests);
        var query = HttpUtility.ParseQueryString(request.Uri!.Query);
        Assert.Equal((HttpMethod.Post, "/substitute"), (request.Method, request.Uri.AbsolutePath));
        Assert.Equal(("7,10", "12,11", "true"), (query["off"], query["on"], query["confirm"]));
    }

    // The plugin has no match record to read when none is on screen, and says so with a 400.
    [Fact]
    public async Task No_match_on_screen_is_no_match()
    {
        Assert.Null(await Client(new EndpointHandler(new() { ["/get"] = null })).GetMatchAsync());
    }

    // The tactics screen lists underlaps and overlaps combined as one more instruction, with an id past the tactic's own.
    // The match's quick changes can't step it, only the instructions it combines.
    [Fact]
    public async Task An_instruction_the_tactic_doesnt_hold_isnt_offered()
    {
        const string instructions = """
            [ { "instruction": "SupportingRuns", "teamInstructionId": 28, "options": [] },
              { "instruction": "SupportingRunsCombined", "teamInstructionId": 100, "options": [] } ]
            """;

        // One answer for every read: the match, the user's team and an empty lineup.
        const string game = """{ "values": { "HomeTeam.UniqueId": 1, "AwayTeam.UniqueId": 2, "Team.UniqueId": 1 }, "items": [] }""";

        var enums = JsonSerializer.Serialize(TacticConstants.Enums.ToDictionary(type => type, _ => new Dictionary<string, long>()));

        var match = await Client(new EndpointHandler(new() { ["/get"] = game, ["/instructions"] = instructions, ["/enums"] = enums }))
            .GetMatchAsync();

        Assert.Equal(["SupportingRuns"], match!.TeamInstructions.Select(instruction => instruction.Key));
    }

    private static MatchEditorBridgeClient Client(HttpMessageHandler game)
    {
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(GameBridge.HttpClientName)
            .Returns(_ => new HttpClient(game, disposeHandler: false) { BaseAddress = new Uri("http://localhost:5121") });

        var bridge = new GameBridge(factory, NullLogger<GameBridge>.Instance);
        var vocabulary = new GameVocabulary(bridge);
        var instructions = new TeamInstructionReader(bridge, vocabulary);
        var tactic = new MatchTacticReader(bridge, vocabulary, instructions);
        return new MatchEditorBridgeClient(bridge, vocabulary, new LiveMatchBridgeClient(bridge, tactic), tactic, instructions);
    }
}
