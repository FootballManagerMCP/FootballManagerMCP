using FootballManager.Domain.Matches;

namespace FootballManager.Tests;

// The changes made to a match's tactic, told from two looks at it, as during a home win when the user went attacking at
// some stage and ended the match defensive, with a substitution at 66'.
public class TacticalChangesTests
{
    private static MatchTactic Kickoff() => new()
    {
        Mentality = "Positive",
        InPossessionFormation = "4231DMWide",
        OutOfPossessionFormation = "4123DMWide",
        TeamInstructions = new Dictionary<string, string?>
        {
            ["Tempo"] = "MuchHigherTempo",
            ["PassingDirectness"] = "PassingStyleMoreDirect",
            ["DefensiveLine"] = "DeeperDefensiveLine"
        },
        Players =
        [
            new MatchTacticPlayer { PlayerId = 2000288509, Name = "Troy Perrett", Position = "AMR", Role = "Winger" },
            new MatchTacticPlayer { PlayerId = 2000582279, Name = "Tom McDermott", Position = "DMR", Role = "DeepLyingPlaymaker" }
        ]
    };

    [Fact]
    public void A_new_mentality_and_instructions_are_seen_with_the_clock_of_the_look()
    {
        var later = Kickoff();
        later.Mentality = "Defensive";
        later.TeamInstructions["Tempo"] = "TempoNone";

        var changes = later.ChangesFrom(Kickoff(), "81:05", "SecondHalf");

        Assert.Equal(
            [
                (TacticalSetting.Mentality, (string?)null, "Positive", "Defensive"),
                (TacticalSetting.TeamInstruction, "Tempo", "MuchHigherTempo", "TempoNone")
            ],
            changes.Select(change => (change.Setting, change.Instruction, change.From!, change.To!)));
        Assert.All(changes, change => Assert.Equal(("81:05", "SecondHalf"), (change.Clock, change.Period)));
    }

    [Fact]
    public void A_substitution_is_a_player_off_and_one_on_in_his_position()
    {
        // Lane came on in Perrett's place: the one who left and the one who came on aren't compared to each other.
        var later = Kickoff();
        later.Players![0] = new MatchTacticPlayer { PlayerId = 2000406935, Name = "Freddie Lane", Position = "AMR", Role = "InsideForward" };

        var changes = later.ChangesFrom(Kickoff(), "66:20", "SecondHalf");

        Assert.Equal(
            [
                (TacticalSetting.PlayerOff, "Troy Perrett", "AMR", (string?)null),
                (TacticalSetting.PlayerOn, "Freddie Lane", null, "AMR")
            ],
            changes.Select(change => (change.Setting, change.Player!, change.From, change.To)));
    }

    [Fact]
    public void A_lineup_the_game_left_unanswered_sends_no_one_off()
    {
        var later = Kickoff();
        later.Players = null;

        Assert.Empty(later.ChangesFrom(Kickoff(), "70:00", "SecondHalf"));
        Assert.Equal(2, later.WithGapsFrom(Kickoff()).Players!.Count);
    }

    [Fact]
    public void A_player_moved_or_given_another_role_is_a_change_for_him()
    {
        var later = Kickoff();
        later.Players![1].Position = "MCR";
        later.Players[1].Role = "BoxToBoxMidfielder";

        var changes = later.ChangesFrom(Kickoff(), "55:00", "SecondHalf");

        Assert.Equal(
            [
                (TacticalSetting.InPossessionPosition, "DMR", "MCR"),
                (TacticalSetting.InPossessionRole, "DeepLyingPlaymaker", "BoxToBoxMidfielder")
            ],
            changes.Select(change => (change.Setting, change.From!, change.To!)));
        Assert.All(changes, change => Assert.Equal("Tom McDermott", change.Player));
    }

    [Fact]
    public void Instructions_named_otherwise_on_a_look_are_not_compared()
    {
        // The catalog's key on one look, the game's property name on the other: nothing is known to have changed.
        var before = new MatchTactic { TeamInstructions = new Dictionary<string, string?> { ["TeamWidth"] = "TeamWidthNone" } };
        var after = new MatchTactic { TeamInstructions = new Dictionary<string, string?> { ["TacticWidth"] = "SetupWiderInPossession" } };

        Assert.Empty(after.ChangesFrom(before, "30:00", "FirstHalf"));
    }

    [Fact]
    public void What_the_game_left_unanswered_on_a_look_hides_no_change_seen_after()
    {
        var log = MatchTacticLog.Begin(new DateOnly(2030, 10, 25), Look("00:00", Kickoff()));

        // A busy game leaves the mentality and an instruction pending, then the user goes attacking.
        var pending = Kickoff();
        pending.Mentality = null;
        pending.TeamInstructions["Tempo"] = null;
        log.Record(Look("40:10", pending));

        var attacking = Kickoff();
        attacking.Mentality = "Attacking";
        log.Record(Look("40:30", attacking));

        var change = Assert.Single(log.Changes);
        Assert.Equal(("40:30", "Positive", "Attacking"), (change.Clock, change.From, change.To));
        Assert.Equal(("00:00", "40:30", "MuchHigherTempo"), (log.WatchedFrom, log.WatchedUntil, log.Current.TeamInstructions["Tempo"]));
    }

    private static LiveMatchTactic Look(string clock, MatchTactic tactic)
    {
        return new LiveMatchTactic { Date = "2030-10-25", TeamId = 1301344, Clock = clock, Period = "FirstHalf", Tactic = tactic };
    }
}
