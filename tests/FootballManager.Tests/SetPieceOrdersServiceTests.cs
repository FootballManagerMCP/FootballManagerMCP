using FluentResults;
using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Application.ResultErrors;
using FootballManager.Application.Services;
using FootballManager.Domain.SetPieces;
using FootballManager.Domain.Tactics.Editing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace FootballManager.Tests;

// The orders on the set piece screen: planned from what the game holds, changed one place at a time.
public class SetPieceOrdersServiceTests
{
    private readonly ISetPieceOrdersGameClient _game = Substitute.For<ISetPieceOrdersGameClient>();
    private readonly SetPieceOrders _orders = new()
    {
        LeftFootedTakers = Entries("A", "B", "C"),
        RightFootedTakers = Entries("D", "E"),
        JobGroups = Entries("G", "H", "I", "J"),
        PenaltyTakers = Entries("A", "D", "C")
    };
    private readonly SetPieceOrdersService _service;

    public SetPieceOrdersServiceTests()
    {
        _game.SetPieces.Returns([SetPieceType.Corner]);
        _game.GetAsync(SetPieceType.Corner, Arg.Any<CancellationToken>()).Returns(_orders);
        _game.MoveUpAsync(default, default, default!).ReturnsForAnyArgs(call =>
        {
            // Setting the call up again, as a test does for another answer, makes it with a null entry.
            if (call.ArgAt<SetPieceOrderEntry?>(2) is null)
            {
                return Task.FromResult(new List<SetPieceOrderEntry>());
            }

            var order = _orders.For(call.ArgAt<SetPieceOrder>(1));
            var from = order.FindIndex(entry => entry.Key == call.ArgAt<SetPieceOrderEntry>(2).Key);
            (order[from], order[from - 1]) = (order[from - 1], order[from]);
            return Task.FromResult(order.ToList());
        });
        _service = new SetPieceOrdersService(_game);
    }

    [Fact]
    public async Task A_dry_run_puts_those_named_first_and_writes_nothing()
    {
        var edit = (await _service.SetAsync(SetPieceType.Corner, new() { JobGroups = [Id("J"), Id("H")] }, apply: false)).Value;

        var step = Assert.Single(edit.Steps);
        Assert.Equal(
            ("Corner: JobGroups", "G, H, I, J", "J, H, G, I", EditStepStatus.Planned), (step.Subject, step.From, step.To, step.Status));
        await _game.DidNotReceiveWithAnyArgs().MoveUpAsync(default, default, default!);
    }

    [Fact]
    public async Task Applied_changes_reach_the_order_asked_for_and_no_other()
    {
        var edit = (await _service.SetAsync(
            SetPieceType.Corner, new() { LeftFootedTakers = [Id("C")], PenaltyTakers = [Id("D")] }, apply: true)).Value;

        Assert.All(edit.Steps, step => Assert.Equal(EditStepStatus.Done, step.Status));
        Assert.Equal(["C", "A", "B"], Names(_orders.LeftFootedTakers));
        Assert.Equal(["D", "A", "C"], Names(_orders.PenaltyTakers));
        Assert.Equal(["D", "E"], Names(_orders.RightFootedTakers));
        Assert.Equal(["G", "H", "I", "J"], Names(_orders.JobGroups));
    }

    [Fact]
    public async Task An_order_already_held_is_unchanged()
    {
        var edit = (await _service.SetAsync(SetPieceType.Corner, new() { RightFootedTakers = [Id("D")] }, apply: true)).Value;

        Assert.Equal(EditStepStatus.Unchanged, Assert.Single(edit.Steps).Status);
        await _game.DidNotReceiveWithAnyArgs().MoveUpAsync(default, default, default!);
    }

    [Fact]
    public async Task A_move_the_game_doesnt_make_stops_the_rest()
    {
        _game.MoveUpAsync(default, default, default!).ReturnsForAnyArgs(Entries("A", "B", "C"));

        var edit = (await _service.SetAsync(
            SetPieceType.Corner, new() { LeftFootedTakers = [Id("C")], PenaltyTakers = [Id("D")] }, apply: true)).Value;

        Assert.Equal([EditStepStatus.Failed, EditStepStatus.Skipped], edit.Steps.Select(step => step.Status));
        Assert.Contains("A, B, C", edit.Steps[0].Detail);
        await _game.ReceivedWithAnyArgs(1).MoveUpAsync(default, default, default!);
    }

    [Fact]
    public async Task Players_outside_the_order_repeats_and_empty_changes_are_refused()
    {
        Assert.Contains("D (68)", Refusal(await _service.SetAsync(SetPieceType.Corner, new() { RightFootedTakers = [Id("A")] }, false)));
        Assert.Contains("more than once", Refusal(await _service.SetAsync(SetPieceType.Corner, new() { PenaltyTakers = [Id("A"), Id("A")] }, false)));
        Assert.Contains("at least one", Refusal(await _service.SetAsync(SetPieceType.Corner, new(), false)));
    }

    [Fact]
    public async Task A_set_piece_without_orders_is_refused()
    {
        Assert.Contains("Corner", Refusal(await _service.SetAsync(SetPieceType.ThrowIn, new() { PenaltyTakers = [Id("A")] }, false)));
        Assert.IsType<ValidationError>(Assert.Single((await _service.GetAsync(SetPieceType.ThrowIn)).Errors));
    }

    [Fact]
    public async Task A_game_that_cant_be_read_is_unavailable()
    {
        _game.GetAsync(default).ThrowsAsyncForAnyArgs(new GameUnavailableException("closed"));

        Assert.IsType<GameUnavailableError>(Assert.Single((await _service.GetAsync(SetPieceType.Corner)).Errors));
    }

    private static int Id(string name)
    {
        return name[0];
    }

    private static List<SetPieceOrderEntry> Entries(params string[] names)
    {
        return names.Select(name => new SetPieceOrderEntry { Key = Id(name) + 1000, Id = Id(name), Name = name }).ToList();
    }

    private static IEnumerable<string?> Names(List<SetPieceOrderEntry> entries)
    {
        return entries.Select(entry => entry.Name);
    }

    private static string Refusal(Result<SetPieceOrdersEdit> result)
    {
        return string.Join(" ", Assert.IsType<ValidationError>(Assert.Single(result.Errors)).ErrorMessages);
    }
}
