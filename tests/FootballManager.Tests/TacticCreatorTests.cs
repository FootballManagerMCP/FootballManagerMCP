using FootballManager.Application.Exceptions;
using FootballManager.Domain.Tactics.Editing;
using FootballManager.Infrastructure.Clients;
using FootballManager.Infrastructure.Constants;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace FootballManager.Tests;

// A tactic in an empty slot comes from the game's tactic creator, step by step as its screen takes them.
public class TacticCreatorTests
{
    private static readonly string[] Steps =
    [
        $"{TacticConstants.CreatorStyle} 1", TacticConstants.CreatorNextEvent,
        $"{TacticConstants.CreatorFormation} InPossession:true 29", TacticConstants.CreatorNextEvent,
        $"{TacticConstants.CreatorFormation} InPossession:false 33", TacticConstants.CreatorConfirmEvent
    ];

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 2)]
    public async Task The_creator_takes_the_style_then_each_phases_formation(int tactics, int slot)
    {
        var game = new TacticCreatorHandler(tactics);

        await Client(game).CreateTacticAsync(slot, "Gegenpress", Formation());

        Assert.Equal(Steps, game.Writes);
    }

    [Fact]
    public async Task A_creator_left_halfway_goes_back_to_its_first_step()
    {
        var game = new TacticCreatorHandler(stage: 2);

        await Client(game).CreateTacticAsync(1, "Gegenpress", Formation());

        Assert.Equal([TacticConstants.CreatorBackEvent, TacticConstants.CreatorBackEvent, .. Steps], game.Writes);
    }

    [Fact]
    public async Task A_choice_the_creator_doesnt_take_stops_it()
    {
        var game = new TacticCreatorHandler(takesChoices: false);

        var refusal = await Assert.ThrowsAsync<GameRejectedException>(() => Client(game).CreateTacticAsync(1, "Gegenpress", Formation()));

        Assert.Contains("Gegenpress", refusal.Message);
        Assert.Single(game.Writes);
    }

    [Fact]
    public async Task A_formation_the_game_doesnt_have_is_refused_before_any_step()
    {
        var game = new TacticCreatorHandler();
        var formation = new ByPhase<string> { InPossession = "4231DMWide", OutOfPossession = "Unknown" };

        await Assert.ThrowsAsync<GameRejectedException>(() => Client(game).CreateTacticAsync(1, "Gegenpress", formation));

        Assert.Empty(game.Writes);
    }

    private static ByPhase<string> Formation()
    {
        return new ByPhase<string> { InPossession = "4231DMWide", OutOfPossession = "44112DM" };
    }

    private static TacticEditorBridgeClient Client(HttpMessageHandler game)
    {
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(GameBridge.HttpClientName)
            .Returns(_ => new HttpClient(game, disposeHandler: false) { BaseAddress = new Uri("http://localhost:5121") });

        var bridge = new GameBridge(factory, NullLogger<GameBridge>.Instance);
        var vocabulary = new GameVocabulary(bridge);
        return new TacticEditorBridgeClient(
            bridge, vocabulary, new TeamInstructionReader(bridge, vocabulary), new PlayerInstructionReader(bridge, vocabulary));
    }
}
