using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Application.ResultErrors;
using FootballManager.Application.Services;
using FootballManager.Domain.Matches;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace FootballManager.Tests;

public class LiveMatchServiceTests
{
    private readonly ILiveMatchGameClient _live = Substitute.For<ILiveMatchGameClient>();
    private readonly IMatchTacticWatcher _watcher = Substitute.For<IMatchTacticWatcher>();
    private readonly MatchesService _matches;

    public LiveMatchServiceTests()
    {
        _matches = new MatchesService(Substitute.For<IMatchesGameClient>(), _live, _watcher, Substitute.For<ITacticLogStore>());
    }

    [Fact]
    public async Task No_match_being_played_is_not_found()
    {
        _live.GetLiveMatchAsync(Arg.Any<CancellationToken>()).Returns((LiveMatch?)null);

        Assert.True((await _matches.GetLiveMatchAsync()).HasError<EntityDoesNotExistError>());
    }

    [Fact]
    public async Task The_match_being_played_comes_as_it_stands()
    {
        _live.GetLiveMatchAsync(Arg.Any<CancellationToken>()).Returns(new LiveMatch { Opponent = "Llanelli Town", Clock = "49:25", GoalsFor = 2 });

        var result = await _matches.GetLiveMatchAsync();

        Assert.True(result.Value is { Opponent: "Llanelli Town", Clock: "49:25", GoalsFor: 2 });
    }

    [Fact]
    public async Task The_match_being_played_comes_with_its_tactic_as_watched()
    {
        _live.GetLiveMatchAsync(Arg.Any<CancellationToken>()).Returns(new LiveMatch { Date = "2030-10-25", Clock = "63:40" });
        _watcher.Current.Returns(new MatchTacticLog
        {
            Date = new DateOnly(2030, 10, 25),
            WatchedFrom = "00:00",
            Current = new MatchTactic { Mentality = "Attacking" },
            Changes = [new TacticalChange { Clock = "63:12", Setting = TacticalSetting.Mentality, From = "Positive", To = "Attacking" }]
        });

        var match = (await _matches.GetLiveMatchAsync()).Value;

        await _watcher.Received(1).LookAsync(Arg.Any<CancellationToken>());
        Assert.Equal(("Attacking", "00:00"), (match.Tactic?.Mentality, match.TacticWatchedFrom));
        Assert.Equal("63:12", Assert.Single(match.TacticalChanges!).Clock);
    }

    [Fact]
    public async Task A_tactic_that_cant_be_read_leaves_the_match_to_be_read()
    {
        _watcher.LookAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new GameUnavailableException("busy"));
        _live.GetLiveMatchAsync(Arg.Any<CancellationToken>()).Returns(new LiveMatch { Date = "2030-10-25" });

        var result = await _matches.GetLiveMatchAsync();

        Assert.True(result.IsSuccess);
        Assert.Null(result.Value.Tactic);
    }

    [Fact]
    public async Task A_game_that_doesnt_answer_is_said_as_such()
    {
        _live.GetLiveMatchAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new GameUnavailableException("closed"));

        Assert.True((await _matches.GetLiveMatchAsync()).HasError<GameUnavailableError>());
    }
}
