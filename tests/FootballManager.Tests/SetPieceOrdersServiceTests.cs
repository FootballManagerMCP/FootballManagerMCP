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
    private readonly ITacticKeeper _keeper = Substitute.For<ITacticKeeper>();
    private readonly SetPieceOrders _orders = new()
    {
        LeftFootedTakers = Entries("A", "B", "C"),
        RightFootedTakers = Entries("D", "E"),
        JobGroups = Entries("G", "H", "I", "J"),
        PenaltyTakers = Entries("A", "D", "C"),
        Squad = Entries("A", "B", "C", "D", "E", "F")
    };
    private readonly SetPieceOrdersService _service;

    public SetPieceOrdersServiceTests()
    {
        _game.SetPieces.Returns([SetPieceType.Corner]);
        _game.GetAsync(SetPieceType.Corner, Arg.Any<CancellationToken>()).Returns(_ => Copy(_orders));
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
        _game.AddTakerAsync(default, default, default!).ReturnsForAnyArgs(call =>
        {
            if (call.ArgAt<SetPieceOrderEntry?>(2) is null)
            {
                return Task.FromResult(new List<SetPieceOrderEntry>());
            }

            _orders.For(call.ArgAt<SetPieceOrder>(1)).Add(call.ArgAt<SetPieceOrderEntry>(2));
            return Task.FromResult(_orders.For(call.ArgAt<SetPieceOrder>(1)).ToList());
        });
        _game.RemoveTakerAsync(default, default, default!).ReturnsForAnyArgs(call =>
        {
            _orders.For(call.ArgAt<SetPieceOrder>(1)).RemoveAll(entry => entry.Key == call.ArgAt<SetPieceOrderEntry>(2).Key);
            return Task.FromResult(_orders.For(call.ArgAt<SetPieceOrder>(1)).ToList());
        });
        _game.MovePlayerUpAsync(default, default!, default!).ReturnsForAnyArgs(call =>
        {
            var players = _orders.JobGroups.First(entry => entry.Key == call.ArgAt<SetPieceOrderEntry>(1).Key).Players;
            var from = players.FindIndex(entry => entry.Key == call.ArgAt<SetPieceOrderEntry>(2).Key);
            (players[from], players[from - 1]) = (players[from - 1], players[from]);
            return Task.FromResult(players.ToList());
        });
        _keeper.PutBackAsync(default!).ReturnsForAnyArgs([]);
        _service = new SetPieceOrdersService(_game, _keeper);
    }

    [Fact]
    public async Task A_dry_run_puts_those_named_first_and_writes_nothing()
    {
        var edit = (await _service.SetAsync(SetPieceType.Corner, new() { JobGroups = [Id("J"), Id("H")] }, apply: false)).Value;

        var step = Assert.Single(edit.Steps);
        Assert.Equal(
            ("Corner: JobGroups", "G, H, I, J", "J, H, G, I", EditStepStatus.Planned), (step.Subject, step.From, step.To, step.Status));
        Assert.Contains("sets them again", Assert.Single(edit.Notes));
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
    public async Task A_squad_player_is_added_in_his_place_and_a_removed_one_leaves()
    {
        var edit = (await _service.SetAsync(
            SetPieceType.Corner, new() { LeftFootedTakers = [Id("A"), Id("F")], RemovedLeftFootedTakers = [Id("C")] }, apply: true)).Value;

        var step = Assert.Single(edit.Steps);
        Assert.Equal(("A, B, C", "A, F, B", EditStepStatus.Done), (step.From, step.To, step.Status));
        Assert.Equal(["A", "F", "B"], Names(_orders.LeftFootedTakers));
    }

    [Fact]
    public async Task A_player_the_game_doesnt_add_fails_the_step()
    {
        _game.AddTakerAsync(default, default, default!).ReturnsForAnyArgs(Entries("A", "B", "C"));

        var edit = (await _service.SetAsync(SetPieceType.Corner, new() { LeftFootedTakers = [Id("F")] }, apply: true)).Value;

        Assert.Equal(EditStepStatus.Failed, Assert.Single(edit.Steps).Status);
        await _game.DidNotReceiveWithAnyArgs().MoveUpAsync(default, default, default!);
    }

    [Fact]
    public async Task The_tactic_read_before_a_change_is_put_back_after_it()
    {
        var kept = new KeptTactic { Tactic = new TacticChanges() };
        _keeper.ReadAsync().ReturnsForAnyArgs(kept);
        _keeper.PutBackAsync(default!).ReturnsForAnyArgs(["set again"]);

        var edit = (await _service.SetAsync(SetPieceType.Corner, new() { LeftFootedTakers = [Id("B")] }, apply: true)).Value;

        Assert.Equal(["set again"], edit.Notes);
        Received.InOrder(() =>
        {
            _keeper.ReadAsync(Arg.Any<CancellationToken>());
            _game.MoveUpAsync(Arg.Any<SetPieceType>(), Arg.Any<SetPieceOrder>(), Arg.Any<SetPieceOrderEntry>(), Arg.Any<CancellationToken>());
            _keeper.PutBackAsync(kept, Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task Nothing_changes_when_the_tactic_cant_be_read_to_put_back()
    {
        _keeper.ReadAsync().ThrowsAsyncForAnyArgs(new GameUnavailableException("busy"));

        var result = await _service.SetAsync(SetPieceType.Corner, new() { LeftFootedTakers = [Id("B")] }, apply: true);

        Assert.IsType<GameUnavailableError>(Assert.Single(result.Errors));
        await _game.DidNotReceiveWithAnyArgs().MoveUpAsync(default, default, default!);
    }

    [Fact]
    public async Task Players_trade_taken_jobs_through_a_free_one()
    {
        var game = GiveJobs(("A", "Near"), ("B", "Far"));

        var edit = (await _service.SetAsync(SetPieceType.Corner, Jobs(("A", "Far"), ("B", "Near")), apply: true)).Value;

        var step = Assert.Single(edit.Steps);
        Assert.Equal(("A: Near, B: Far", "A: Far, B: Near", EditStepStatus.Done), (step.From, step.To, step.Status));
        Assert.Equal(["A>Edge", "B>Near", "A>Far"], game);
        Assert.Contains("first routine only", edit.Notes[0]);
    }

    [Fact]
    public async Task A_free_job_is_given_in_one_go_and_a_dry_run_gives_none()
    {
        var game = GiveJobs(("A", "Near"), ("B", "Far"));

        Assert.Equal(EditStepStatus.Planned, (await _service.SetAsync(SetPieceType.Corner, Jobs(("A", "Edge")), apply: false)).Value.Steps[0].Status);
        Assert.Empty(game);

        await _service.SetAsync(SetPieceType.Corner, Jobs(("A", "Edge")), apply: true);
        Assert.Equal(["A>Edge"], game);
    }

    [Theory]
    [InlineData("A", "Far", "taken by B")]
    [InlineData("A", "Nowhere", "He can have: Near, Far, Edge")]
    [InlineData("C", "Edge", "has no job in this routine")]
    public async Task A_job_that_cant_be_given_is_refused_with_the_reason(string player, string job, string reason)
    {
        var game = GiveJobs(("A", "Near"), ("B", "Far"));

        var result = await _service.SetAsync(SetPieceType.Corner, Jobs((player, job)), apply: true);

        Assert.Contains(reason, Assert.IsType<ValidationError>(Assert.Single(result.Errors)).ErrorMessages.Single());
        Assert.Empty(game);
    }

    [Fact]
    public async Task Jobs_and_orders_dont_go_together()
    {
        GiveJobs(("A", "Near"));
        var changes = Jobs(("A", "Edge"));
        changes.PenaltyTakers = [Id("D")];

        Assert.Contains("change the orders first", Assert.IsType<ValidationError>(
            Assert.Single((await _service.SetAsync(SetPieceType.Corner, changes, apply: true)).Errors)).ErrorMessages.Single());
    }

    // Jobs held by at most one player, except Edge. Returns what the game is asked to do, as it's asked.
    private List<string> GiveJobs(params (string Player, string Job)[] held)
    {
        var jobs = held.ToDictionary(entry => entry.Player, entry => entry.Job);
        var asked = new List<string>();

        List<SetPiecePlayerJob> Read()
        {
            return jobs.Select(entry => new SetPiecePlayerJob
            {
                Key = Id(entry.Key), PlayerId = Id(entry.Key), PlayerName = entry.Key, Job = entry.Value,
                Options = new[] { "Near", "Far", "Edge" }
                    .Select(job => new SetPieceJobOption(job, job != "Edge" && job != entry.Value && jobs.ContainsValue(job))).ToList()
            }).ToList();
        }

        _game.GetAsync(SetPieceType.Corner, Arg.Any<CancellationToken>()).Returns(_ => new SetPieceOrders { PenaltyTakers = Entries("A", "D"), Jobs = Read() });
        _game.SetJobAsync(default, default!, default!).ReturnsForAnyArgs(call =>
        {
            var player = call.ArgAt<SetPiecePlayerJob>(1).PlayerName!;
            asked.Add($"{player}>{call.ArgAt<string>(2)}");
            jobs[player] = call.ArgAt<string>(2);
            return Task.FromResult(Read());
        });
        return asked;
    }

    private static SetPieceOrderChanges Jobs(params (string Player, string Job)[] jobs)
    {
        return new() { Jobs = jobs.Select(change => new SetPieceJobChange { PlayerId = Id(change.Player), Job = change.Job }).ToList() };
    }

    [Fact]
    public async Task Players_change_places_within_one_group()
    {
        _orders.JobGroups[1].Players = Entries("A", "B", "C");

        var edit = (await _service.SetAsync(
            SetPieceType.Corner, new() { JobGroup = Id("H"), JobGroupPlayers = [Id("C"), Id("A")] }, apply: true)).Value;

        Assert.Equal(("Corner: H", "C, A, B"), (Assert.Single(edit.Steps).Subject, edit.Steps[0].To));
        Assert.Equal(["C", "A", "B"], Names(_orders.JobGroups[1].Players));
    }

    [Fact]
    public async Task Changes_that_cant_be_made_to_takers_or_a_group_are_refused()
    {
        Assert.Contains("A (65)", Refusal(await _service.SetAsync(SetPieceType.Corner, new() { RemovedLeftFootedTakers = [Id("D")] }, false)));
        Assert.Contains("has to stay", Refusal(await _service.SetAsync(SetPieceType.Corner, new() { RemovedRightFootedTakers = [Id("D"), Id("E")] }, false)));
        Assert.Contains("both listed and removed", Refusal(await _service.SetAsync(
            SetPieceType.Corner, new() { LeftFootedTakers = [Id("A")], RemovedLeftFootedTakers = [Id("A")] }, false)));
        Assert.Contains("H (72)", Refusal(await _service.SetAsync(SetPieceType.Corner, new() { JobGroupPlayers = [Id("A")] }, false)));
        Assert.Contains("H (72)", Refusal(await _service.SetAsync(SetPieceType.Corner, new() { JobGroup = Id("H") }, false)));
    }

    [Fact]
    public async Task An_order_already_held_is_unchanged()
    {
        var edit = (await _service.SetAsync(SetPieceType.Corner, new() { RightFootedTakers = [Id("D")] }, apply: true)).Value;

        Assert.Equal(EditStepStatus.Unchanged, Assert.Single(edit.Steps).Status);
        Assert.Empty(edit.Notes);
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
        Assert.Contains("D (68)", Refusal(await _service.SetAsync(SetPieceType.Corner, new() { PenaltyTakers = [Id("Z")] }, false)));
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

    // As the game client, which reads the lists afresh.
    private static SetPieceOrders Copy(SetPieceOrders orders)
    {
        return new SetPieceOrders
        {
            LeftFootedTakers = orders.LeftFootedTakers.ToList(),
            RightFootedTakers = orders.RightFootedTakers.ToList(),
            JobGroups = orders.JobGroups.ToList(),
            PenaltyTakers = orders.PenaltyTakers.ToList(),
            Squad = orders.Squad.ToList()
        };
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
