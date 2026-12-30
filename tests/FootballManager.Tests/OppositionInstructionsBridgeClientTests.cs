using System.Text.Json;
using System.Web;
using FootballManager.Api.Requests.Tactics.Opposition;
using FootballManager.Api.Responses.Tactics.Opposition;
using FootballManager.Application.Exceptions;
using FootballManager.Domain.Tactics;
using FootballManager.Domain.Tactics.Opposition;
using FootballManager.Infrastructure.Clients;
using FootballManager.Infrastructure.Dtos.Tactics;
using Mapster;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace FootballManager.Tests;

// Rows and answers are as a running game gave them for a left winger.
public class OppositionInstructionsBridgeClientTests
{
    private const string Row = """
        { "player.UniqueId": 2000250907, "player.Name": "A Winger", "Index": 9, "Position": 2097168,
          "OppositionPlayerPersonalisedInstructionsUsed": true, "OppositionPlayerMarking": 1,
          "OppositionPlayerPressingTrigger": 0, "OppositionPlayerTackling": 3, "OppositionPlayerShowOnToFoot": 1 }
        """;

    [Fact]
    public void A_row_reaches_the_answer_by_key()
    {
        var player = JsonSerializer.Deserialize<BridgeOppositionRowDto>(Row)!.Adapt<OppositionPlayer>(Config()).Adapt<OppositionPlayerResponse>(Config());

        Assert.Equal((2000250907, "A Winger", "DCR", true), (player.PlayerId, player.Name, player.Position, player.UsesOwnInstructions));
        Assert.Equal(
            ("Never", null, "Hard", "LeftFoot"),
            (player.Instructions.TightMarking, player.Instructions.TriggerPress, player.Instructions.Tackling, player.Instructions.ShowOntoFoot));
    }

    [Fact]
    public void A_positions_row_keeps_its_instructions()
    {
        var position = JsonSerializer.Deserialize<BridgeOppositionRowDto>(Row)!.Adapt<OppositionPosition>(Config()).Adapt<OppositionPositionResponse>(Config());

        Assert.Equal(("DCR", "Hard"), (position.Position, position.Instructions.Tackling));
    }

    [Fact]
    public void A_request_keeps_what_it_leaves_out_as_null()
    {
        var change = new OppositionPlayerChangeRequest { PlayerId = 7, TriggerPress = "Always" }.Adapt<OppositionPlayerChange>(Config());

        Assert.Equal((7, "Always", null), (change.PlayerId, change.Instructions.TriggerPress, change.Instructions.Tackling));
    }

    [Theory]
    [InlineData(OppositionInstruction.TightMarking, "Never", "OppositionPlayerMarking", 1)]
    [InlineData(OppositionInstruction.TriggerPress, "Always", "OppositionPlayerPressingTrigger", 2)]
    [InlineData(OppositionInstruction.Tackling, "None", "OppositionPlayerTackling", 0)]
    [InlineData(OppositionInstruction.ShowOntoFoot, "WeakerFoot", "OppositionPlayerShowOnToFoot", 3)]
    public async Task An_instruction_is_set_for_the_players_own_place(OppositionInstruction instruction, string option, string path, int value)
    {
        var game = new EndpointHandler(new Dictionary<string, string?>
        {
            ["/set"] = $$"""{ "path": "{{path}}", "before": 2, "written": { "PropertyValue": {{value}} }, "after": {{value}} }"""
        });

        var outcome = await Client(game).SetAsync(Winger(), instruction, option);

        Assert.Equal(option, outcome.After);
        var request = Assert.Single(game.Requests);
        var query = HttpUtility.ParseQueryString(request.RequestUri!.Query);
        Assert.Equal((HttpMethod.Post, path), (request.Method, query["path"]));
        Assert.Equal($"@{path}Options[PropertyValue={value}].RowData", query["value"]);
        Assert.Equal(["Boolean:false", "TeamSelectionIndex:9", "PositionMask:u:4096", "SelectedObjectList:0"], query.GetValues("ctx")!);
    }

    [Fact]
    public async Task An_instruction_the_game_doesnt_answer_isnt_none()
    {
        var game = new EndpointHandler(new Dictionary<string, string?>
        {
            ["/get"] = """{ "count": 1, "items": [ { "values": { "Index": 9 }, "pending": ["OppositionPlayerMarking"] } ] }"""
        });

        await Assert.ThrowsAsync<GameUnavailableException>(() => Client(game).GetAsync());
    }

    private static OppositionPlayer Winger()
    {
        return new OppositionPlayer { PlayerId = 1, Name = "A Winger", Index = 9, Position = new TacticalPosition(PitchPosition.AML), UsesOwnInstructions = true };
    }

    // A config of its own: the shared one may be in use by tests running alongside.
    private static TypeAdapterConfig Config()
    {
        var config = new TypeAdapterConfig();
        new Infrastructure.Mappings.MappingConfig().Register(config);
        new Api.Mappings.MappingConfig().Register(config);
        return config;
    }

    private static OppositionInstructionsBridgeClient Client(HttpMessageHandler game)
    {
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(GameBridge.HttpClientName)
            .Returns(_ => new HttpClient(game, disposeHandler: false) { BaseAddress = new Uri("http://localhost:5121") });

        return new OppositionInstructionsBridgeClient(new GameBridge(factory, NullLogger<GameBridge>.Instance));
    }
}
