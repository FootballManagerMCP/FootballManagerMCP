using FootballManager.Application.Interfaces;
using FootballManager.Application.ResultErrors;
using FootballManager.Application.Services;
using FootballManager.Domain.Players;
using FootballManager.Domain.Scouting;
using NSubstitute;

namespace FootballManager.Tests;

public class NamedShortlistTests
{
    private readonly IScoutingGameClient _game = Substitute.For<IScoutingGameClient>();
    private readonly ScoutingService _scouting;
    private readonly ScoutingEditingService _editing;

    public NamedShortlistTests()
    {
        _scouting = new ScoutingService(_game, Substitute.For<IPlayerSearchGameClient>());
        _editing = new ScoutingEditingService(Substitute.For<IScoutingEditorGameClient>(), _game);
        _game.GetShortlistsAsync().Returns([
            new Shortlist { Name = "(Par défaut)", IsDefault = true, IsSelected = true },
            new Shortlist { Name = "Défense" },
            new Shortlist { Name = "Defense" },
            new Shortlist { Name = "Latéraux" }
        ]);
    }

    [Theory]
    [InlineData("Defense", "Defense", "Defense")]
    [InlineData(" lateraux ", "Latéraux", "Latéraux")]
    [InlineData(null, null, "(Par défaut)")]
    public async Task Read_reports_which_shortlist_the_game_returned(string? name, string? requested, string actual)
    {
        _game.GetPlayersAsync(ScoutingSource.Shortlist, null, FocusPool.Recommended,
                Arg.Any<IReadOnlyCollection<AttributeDefinition>>(), false, false, null, default, requested)
            .Returns(new ScoutedPlayerPage { Shortlist = actual });

        var result = await _scouting.GetPlayersAsync(ScoutingSource.Shortlist, shortlist: name);

        Assert.True(result.IsSuccess);
        Assert.Equal(actual, result.Value.Shortlist);
        await _game.Received(1).GetPlayersAsync(ScoutingSource.Shortlist, null, FocusPool.Recommended,
            Arg.Any<IReadOnlyCollection<AttributeDefinition>>(), false, false, null, default, requested);
    }

    [Fact]
    public async Task The_dropdown_count_is_independent_of_table_size_and_limit()
    {
        _game.GetPlayersAsync(ScoutingSource.Shortlist, null, FocusPool.Recommended,
                Arg.Any<IReadOnlyCollection<AttributeDefinition>>(), false, false, null, default, "Latéraux")
            .Returns(new ScoutedPlayerPage
            {
                Shortlist = "Latéraux",
                ShortlistSize = 3,
                Total = 2,
                Players = [new ScoutedPlayer { Id = 1, Name = "Alex" }, new ScoutedPlayer { Id = 2, Name = "Robin" }]
            });

        var result = await _scouting.GetPlayersAsync(ScoutingSource.Shortlist, limit: 1, shortlist: "Latéraux");

        Assert.True(result.IsSuccess);
        Assert.Equal(3, result.Value.ShortlistSize);
        Assert.Equal(2, result.Value.Total);
        Assert.Single(result.Value.Players);
    }

    [Fact]
    public async Task A_name_is_only_allowed_with_the_shortlist_source()
    {
        var result = await _scouting.GetPlayersAsync(ScoutingSource.Search, shortlist: "Defense");

        Assert.True(result.HasError<ValidationError>(error => error.PropertyName == "shortlist"));
        Assert.Empty(_game.ReceivedCalls());
    }

    [Theory]
    [InlineData("Missing")]
    [InlineData("defense")]
    public async Task Unknown_and_ambiguous_names_are_refused(string name)
    {
        var read = await _scouting.GetPlayersAsync(ScoutingSource.Shortlist, shortlist: name);
        var select = await _editing.ChangeShortlistAsync(name, delete: false, apply: true);

        Assert.True(read.HasError<ValidationError>(error => error.PropertyName == "shortlist"));
        Assert.True(select.HasError<ValidationError>(error => error.PropertyName == "name"));
        Assert.All(_game.ReceivedCalls(), call => Assert.Equal(nameof(IScoutingGameClient.GetShortlistsAsync), call.GetMethodInfo().Name));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task The_default_shortlist_cannot_be_deleted(bool apply)
    {
        var result = await _editing.ChangeShortlistAsync("(Par défaut)", delete: true, apply);

        Assert.True(result.HasError<ValidationError>(error => error.PropertyName == "name"));
        await _game.DidNotReceive().DeleteShortlistAsync(Arg.Any<string>());
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task Selection_and_deletion_write_only_on_apply(bool delete, bool apply)
    {
        var result = await _editing.ChangeShortlistAsync("  Defense  ", delete, apply);

        Assert.True(result.IsSuccess);
        Assert.Equal("Defense", result.Value.Name);
        Assert.Equal(apply, result.Value.Applied);
        await _game.Received(apply && delete ? 1 : 0).DeleteShortlistAsync("Defense");
        await _game.Received(apply && !delete ? 1 : 0).SelectShortlistAsync("Defense");
    }
}
