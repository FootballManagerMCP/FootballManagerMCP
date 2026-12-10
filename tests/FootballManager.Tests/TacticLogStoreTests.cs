using FootballManager.Domain.Matches;
using FootballManager.Infrastructure.Repositories;
using FootballManager.Infrastructure.Settings;
using Microsoft.Extensions.Logging.Abstractions;

namespace FootballManager.Tests;

// The tactic logs kept on disk, one per match, so a watched match's changes outlive the match screen and the API.
public sealed class TacticLogStoreTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "mcpfm-tests", Guid.NewGuid().ToString("N"));
    private readonly FileTacticLogStore _store;

    public TacticLogStoreTests()
    {
        var settings = new InfrastructureSettings { GameBridgeBaseUrl = "http://localhost:5121", TacticLogFolder = _folder };
        _store = new FileTacticLogStore(settings, NullLogger<FileTacticLogStore>.Instance);
    }

    [Fact]
    public async Task A_saved_log_is_found_again_by_team_and_date()
    {
        var log = new MatchTacticLog
        {
            Date = new DateOnly(2030, 10, 25),
            TeamId = 1301344,
            WatchedFrom = "00:00",
            WatchedUntil = "90:00",
            Current = new MatchTactic { TeamInstructions = new Dictionary<string, string?> { ["Tempo"] = "TempoNone" } },
            Changes = [new TacticalChange { Clock = "81:05", Setting = TacticalSetting.TeamInstruction, Instruction = "Tempo", From = "MuchHigherTempo", To = "TempoNone" }]
        };

        await _store.SaveAsync(log);
        var found = await _store.FindAsync(1301344, new DateOnly(2030, 10, 25));

        Assert.NotNull(found);
        Assert.Equal(("90:00", "TempoNone"), (found.WatchedUntil, found.Current.TeamInstructions["Tempo"]));
        Assert.Equal((TacticalSetting.TeamInstruction, "Tempo"), (found.Changes.Single().Setting, found.Changes.Single().Instruction));
    }

    [Fact]
    public async Task A_match_that_wasnt_watched_has_no_log()
    {
        Assert.Null(await _store.FindAsync(1301344, new DateOnly(2030, 11, 1)));
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }
}
