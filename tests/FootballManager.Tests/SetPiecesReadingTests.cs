using FootballManager.Domain.SetPieces;
using FootballManager.Infrastructure.Clients;
using FootballManager.Infrastructure.Mappings;
using Mapster;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace FootballManager.Tests;

public class SetPiecesReadingTests
{
    public SetPiecesReadingTests()
    {
        new MappingConfig().Register(TypeAdapterConfig.GlobalSettings);
    }

    [Fact]
    public async Task Says_who_is_in_charge_and_who_takes_the_penalties()
    {
        var setPieces = await ReadAsync();

        Assert.True(setPieces.HaveBeenCreated);
        Assert.Equal(("The Manager", "The Assistant", null), (setPieces.RoutinesBy, setPieces.PlayersBy, setPieces.TakersBy));
        Assert.Equal(["Left Foot", "Right Foot"], setPieces.PenaltyTakers);
    }

    [Fact]
    public async Task Set_pieces_without_a_routine_are_left_out()
    {
        var setPieces = await ReadAsync();

        Assert.Equal([SetPieceType.Corner, SetPieceType.DefensiveThirdThrowIn], setPieces.Attacking.Select(routine => routine.Type));
        Assert.Equal([SetPieceType.Corner], setPieces.Defending.Select(routine => routine.Type));
    }

    [Fact]
    public async Task A_corner_gives_each_sides_taker_and_jobs_in_the_games_words()
    {
        var corner = (await ReadAsync()).Attacking[0];

        Assert.Equal(("Premier poteau", "Corner rentrant", null), (corner.Strategy, corner.Delivery, corner.Layout));
        Assert.Equal([(PitchSide.Left, "Right Foot"), (PitchSide.Right, "Left Foot")], corner.Plans.Select(plan => (plan.Side!.Value, plan.Taker!)));
        Assert.Equal(["Attaquer: Tall One", "Rôder: Left Foot"], Jobs(corner.Plans[0]));
        Assert.Equal(["Attaquer: Tall One", "Rôder: Right Foot"], Jobs(corner.Plans[1]));
    }

    [Fact]
    public async Task The_same_taker_on_both_sides_makes_one_plan()
    {
        var throwIn = (await ReadAsync()).Attacking[1];

        var plan = Assert.Single(throwIn.Plans);
        Assert.Equal((null, "Tall One"), (plan.Side, plan.Taker));
        Assert.Empty(plan.Jobs);
        Assert.Equal((2, "Conserver le ballon", null, null), (throwIn.Routines, throwIn.Layout, throwIn.Strategy, throwIn.Delivery));
    }

    [Fact]
    public async Task Defending_has_no_taker_and_keeps_a_player_the_squad_doesnt_list()
    {
        var corner = Assert.Single((await ReadAsync()).Defending);

        var plan = Assert.Single(corner.Plans);
        Assert.Null(plan.Taker);
        Assert.Equal(["Marquage de zone: #9"], Jobs(plan));
        Assert.Equal((null, null), (corner.Strategy, corner.Delivery));
    }

    private static IEnumerable<string> Jobs(SetPiecePlan plan)
    {
        return plan.Jobs.Select(job => $"{job.Job}: {string.Join(", ", job.Players)}");
    }

    private static Task<TeamSetPieces> ReadAsync()
    {
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(GameBridge.HttpClientName)
            .Returns(_ => new HttpClient(new SetPiecesHandler()) { BaseAddress = new Uri("http://localhost:5121") });

        return new SetPiecesBridgeClient(new GameBridge(factory, NullLogger<GameBridge>.Instance)).GetSetPiecesAsync();
    }
}
