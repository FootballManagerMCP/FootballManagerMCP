using System.Web;
using FootballManager.Application.Exceptions;
using FootballManager.Domain.Tactics.Editing;
using FootballManager.Infrastructure.Clients;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace FootballManager.Tests;

// The answers are as a running game gave them for a defensive midfielder ahead of a match against Brighton.
public class MarkingTargetReaderTests
{
    private const string Groups = """
        [ { "group": "MarkingTarget", "groupId": 14, "name": "Marking Target", "options": [
            { "option": "PI_MARK_SPECIFIC_PLAYER", "id": 34, "name": "Mark Specific" },
            { "option": "PI_MARK_SPECIFIC_POSITION", "id": 35, "name": "Mark Position" },
            { "option": "PI_NONE", "id": 0, "name": "Standard" } ] } ]
        """;

    private const string Positions = """
        [ { "DisplayValue": "None", "PropertyValue": 0 }, { "DisplayValue": "DM (CL)", "PropertyValue": 1048704 },
          { "DisplayValue": "AM (C)", "PropertyValue": 8192 }, { "DisplayValue": "ST (R)", "PropertyValue": 32768 } ]
        """;

    private const string Opponents = """
        [ { "DisplayValue": "None", "PropertyValue": -1 }, { "DisplayValue": "Jack Hinshelwood (AM (C))", "PropertyValue": 8 } ]
        """;

    [Fact]
    public async Task Positions_go_by_their_code()
    {
        var targets = await ReadAsync(35, 8192, Positions);

        Assert.Equal((MarkingInstructions.Position, new MarkingTarget(8192, "AMC")), (targets.Instruction, targets.Held));
        Assert.Equal([new MarkingTarget(1048704, "DML"), new MarkingTarget(8192, "AMC")], targets.Options);
    }

    [Fact]
    public async Task Opponents_go_by_the_games_label()
    {
        var targets = await ReadAsync(34, 8, Opponents);

        Assert.Equal(new MarkingTarget(8, "Jack Hinshelwood (AM (C))"), targets.Held);
        Assert.Equal(MarkingInstructions.Player, targets.Instruction);
        Assert.Single(targets.Options);
    }

    [Theory]
    [InlineData(35, 0, Positions)]
    [InlineData(34, -1, Opponents)]
    public async Task No_target_chosen_is_none(int instruction, long held, string options)
    {
        Assert.Null((await ReadAsync(instruction, held, options)).Held);
    }

    [Fact]
    public async Task Without_the_instruction_there_are_no_targets()
    {
        var targets = await ReadAsync(0, 0, "[]");

        Assert.Equal("None", targets.Instruction);
        Assert.Null(targets.Held);
        Assert.Empty(targets.Options);
    }

    [Fact]
    public async Task An_answer_that_never_comes_isnt_no_target()
    {
        await Assert.ThrowsAsync<GameUnavailableException>(() => ReadAsync(35, null, "null"));
    }

    [Fact]
    public async Task A_target_is_written_as_the_option_of_its_value()
    {
        var game = new EndpointHandler(new Dictionary<string, string?>
        {
            ["/player-instructions"] = Groups,
            ["/set"] = """{ "path": "SelectedPlayerInstructionExtraValue", "before": 8192, "after": 16384 }"""
        });
        var bridge = Bridge(game);
        var vocabulary = new GameVocabulary(bridge);
        var client = new TacticEditorBridgeClient(
            bridge, vocabulary, new TeamInstructionReader(bridge, vocabulary), new PlayerInstructionReader(bridge, vocabulary));

        var after = await client.SetMarkingTargetAsync(6, new MarkingTarget(16384, "ST"));

        Assert.Equal(16384, after);
        var request = Assert.Single(game.Requests, sent => sent.RequestUri!.AbsolutePath == "/set");
        var query = HttpUtility.ParseQueryString(request.RequestUri!.Query);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("SelectedPlayerInstructionExtraValue", query["path"]);
        Assert.Equal("@SelectedPlayerInstructionExtraValuesList[PropertyValue=16384]", query["value"]);
        Assert.Equal(
            ["Boolean:true", "InPossession:false", "TeamSelectionIndex:6", "PlayerInstructionGroupID:14"], query.GetValues("ctx")!);
    }

    private static Task<MarkingTargets> ReadAsync(int instruction, long? held, string options)
    {
        var bridge = Bridge(new EndpointHandler(new Dictionary<string, string?>
        {
            ["/player-instructions"] = Groups,
            ["/get"] = $$"""
                { "values": { "SelectedPlayerInstruction": {{instruction}}, "SelectedPlayerInstructionExtraValue": {{held?.ToString() ?? "null"}},
                  "SelectedPlayerInstructionExtraValuesList": {{options}} } }
                """
        }));

        return new PlayerInstructionReader(bridge, new GameVocabulary(bridge)).ReadMarkingTargetsAsync(6, CancellationToken.None);
    }

    private static GameBridge Bridge(HttpMessageHandler game)
    {
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(GameBridge.HttpClientName)
            .Returns(_ => new HttpClient(game, disposeHandler: false) { BaseAddress = new Uri("http://localhost:5121") });

        return new GameBridge(factory, NullLogger<GameBridge>.Instance);
    }
}
