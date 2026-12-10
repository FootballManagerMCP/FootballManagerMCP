using FootballManager.Application.Interfaces;
using FootballManager.Application.Services;
using FootballManager.Domain.Matches;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

namespace FootballManager.Tests;

// The user's match watched look by look, its tactic's changes kept with the clock they were seen at, and kept after the
// final whistle for the match's own reading.
public class MatchTacticWatcherTests
{
    private const int Ours = 1301344;
    private static readonly DateOnly MatchDay = new(2030, 10, 25);

    private readonly ILiveMatchGameClient _live = Substitute.For<ILiveMatchGameClient>();
    private readonly ITacticLogStore _store = Substitute.For<ITacticLogStore>();
    private readonly MatchTacticWatcher _watcher;

    public MatchTacticWatcherTests()
    {
        var scopes = new ServiceCollection().AddScoped(_ => _live).BuildServiceProvider().GetRequiredService<IServiceScopeFactory>();
        _watcher = new MatchTacticWatcher(scopes, _store);
    }

    [Fact]
    public async Task The_first_look_begins_the_log_with_the_tactic_as_it_stands()
    {
        Playing(Look("00:00", "Positive"));

        Assert.True(await _watcher.LookAsync());

        Assert.Equal(("00:00", "Positive"), (_watcher.Current?.WatchedFrom, _watcher.Current?.Start.Mentality));
        Assert.Empty(_watcher.Current!.Changes);
        await _store.Received(1).SaveAsync(_watcher.Current, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task A_change_between_two_looks_is_kept_with_the_clock_it_was_seen_at()
    {
        Playing(Look("00:00", "Positive"));
        await _watcher.LookAsync();

        Playing(Look("63:12", "Attacking"));
        await _watcher.LookAsync();

        var change = Assert.Single(_watcher.Current!.Changes);
        Assert.Equal(("63:12", TacticalSetting.Mentality, "Positive", "Attacking"), (change.Clock, change.Setting, change.From, change.To));
    }

    [Fact]
    public async Task The_numbers_are_taken_at_the_first_look_and_whenever_something_changed()
    {
        _live.GetLiveNumbersAsync(Arg.Any<CancellationToken>()).Returns(new MatchNumbers { GoalsFor = 1 });

        foreach (var (clock, mentality) in new[] { ("00:00", "Positive"), ("20:00", "Positive"), ("40:00", "Attacking") })
        {
            Playing(Look(clock, mentality));
            await _watcher.LookAsync();
        }

        Assert.Equal([("00:00", 0), ("40:00", 1)], _watcher.Current!.Marks.Select(mark => (mark.Clock!, mark.ChangeCount)));
        await _live.Received(2).GetLiveNumbersAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task No_match_being_played_ends_the_log()
    {
        Playing(Look("90:00", "Defensive"));
        await _watcher.LookAsync();

        Playing(null);

        Assert.False(await _watcher.LookAsync());
        Assert.Null(_watcher.Current);
    }

    [Fact]
    public async Task A_log_saved_before_the_api_restarted_carries_on()
    {
        var saved = MatchTacticLog.Begin(MatchDay, Look("00:00", "Positive"));
        _store.FindAsync(Ours, MatchDay, Arg.Any<CancellationToken>()).Returns(saved);
        Playing(Look("70:45", "Defensive"));

        await _watcher.LookAsync();

        Assert.Same(saved, _watcher.Current);
        Assert.Equal(("70:45", "Defensive"), (saved.Changes.Single().Clock, saved.Changes.Single().To));
    }

    [Fact]
    public async Task A_watched_match_is_read_with_its_tactical_changes()
    {
        var log = MatchTacticLog.Begin(MatchDay, Look("00:00", "Positive"));
        log.Record(Look("63:12", "Attacking"));
        _store.FindAsync(Ours, MatchDay, Arg.Any<CancellationToken>()).Returns(log);

        var match = (await Matches(Played(Ours)).GetMatchAsync("2030-10-25")).Value;

        Assert.Equal(("00:00", "63:12"), (match.TacticWatchedFrom, match.TacticWatchedUntil));
        Assert.Equal("Attacking", Assert.Single(match.TacticalChanges!).To);
    }

    [Fact]
    public async Task A_match_that_wasnt_watched_has_no_tactical_changes()
    {
        var match = (await Matches(Played(Ours)).GetMatchAsync("2030-10-25")).Value;

        Assert.Null(match.TacticalChanges);
    }

    private void Playing(LiveMatchTactic? look)
    {
        _live.GetLiveTacticAsync(Arg.Any<CancellationToken>()).Returns(look);
    }

    private static LiveMatchTactic Look(string clock, string mentality)
    {
        return new LiveMatchTactic
        {
            Date = "2030-10-25",
            TeamId = Ours,
            Opponent = "Holywell Town",
            Clock = clock,
            Period = "SecondHalf",
            Tactic = new MatchTactic { Mentality = mentality }
        };
    }

    private MatchesService Matches(MatchDetail played)
    {
        var games = Substitute.For<IMatchesGameClient>();
        games.GetMatchAsync(MatchDay, Arg.Any<CancellationToken>()).Returns(played);
        return new MatchesService(games, _live, _watcher, _store);
    }

    private static MatchDetail Played(int teamId)
    {
        return new MatchDetail
        {
            Summary = new MatchSummary
            {
                Date = MatchDay,
                TeamId = teamId,
                IsPlayed = true,
                Home = new MatchSide { TeamId = teamId, TeamName = "Caernarfon Town" },
                Away = new MatchSide { TeamId = 1937, TeamName = "Holywell Town" }
            }
        };
    }
}
