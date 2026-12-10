using FootballManager.Domain.Matches;

namespace FootballManager.Tests;

// A watched match split at the user's changes, as during a cup win: attacking just before half-time and straight back,
// attacking again on the hour with a substitution three minutes later, and defensive at 87'.
public class MatchSpellsTests
{
    private static readonly MatchMark FullTime = Mark("90:00", 0, goalsFor: 2, xg: 2.1, shots: 15, possession: 57);

    private static MatchTacticLog Log()
    {
        return new MatchTacticLog
        {
            Date = new DateOnly(2030, 11, 6),
            Start = new MatchTactic { Mentality = "Positive", InPossessionFormation = "4231DMWide" },
            Changes =
            [
                Change("42:14", TacticalSetting.Mentality, "Positive", "Attacking"),
                Change("43:15", TacticalSetting.Mentality, "Attacking", "Positive"),
                Change("63:17", TacticalSetting.Mentality, "Positive", "Attacking"),
                Change("66:20", TacticalSetting.PlayerOff, "AMR", null),
                Change("66:20", TacticalSetting.PlayerOn, null, "AMR"),
                Change("87:00", TacticalSetting.Mentality, "Attacking", "Defensive")
            ],
            Marks =
            [
                Mark("00:00", 0, goalsFor: 0, xg: 0, shots: 0, possession: 50),
                Mark("42:14", 1, goalsFor: 1, xg: 0.8, shots: 6, possession: 60),
                Mark("43:15", 1, goalsFor: 1, xg: 0.8, shots: 6, possession: 60),
                Mark("63:17", 1, goalsFor: 1, xg: 1.2, shots: 9, possession: 58),
                Mark("66:20", 2, goalsFor: 1, xg: 1.3, shots: 10, possession: 58),
                Mark("87:00", 1, goalsFor: 2, xg: 2.0, shots: 14, possession: 57)
            ]
        };
    }

    [Fact]
    public void Spells_shorter_than_ten_minutes_join_the_next_and_a_short_last_one_the_one_before()
    {
        var spells = MatchSpells.Of(Log(), FullTime, ongoing: false);

        Assert.Equal(
            [("00:00", "42:14", "Positive"), ("42:14", "63:17", "Positive"), ("63:17", "90:00", "Attacking")],
            spells.Select(spell => (spell.From!, spell.To!, spell.Mentality!)));
        Assert.Equal([0, 2, 3], spells.Select(spell => spell.Changes.Count));
        Assert.Equal("Defensive", Assert.Single(spells[2].LateChanges).To);
    }

    [Fact]
    public void A_spell_has_the_score_and_the_numbers_made_in_it()
    {
        var spells = MatchSpells.Of(Log(), FullTime, ongoing: false);

        Assert.Equal((1, 0, 0.8, 6), (spells[0].GoalsFor!.Value, spells[0].GoalsAgainst!.Value, spells[0].For!.ExpectedGoals!.Value, spells[0].For!.Shots!.Value));
        Assert.Equal((1, 6), (spells[2].GoalsFor!.Value, spells[2].For!.Shots!.Value));
        Assert.Equal(0.9, spells[2].For!.ExpectedGoals!.Value, precision: 6);
        Assert.Equal(26.72, spells[2].Minutes!.Value, precision: 2);
    }

    [Fact]
    public void Possession_in_a_spell_is_weighted_by_the_minutes_played()
    {
        // 60% over the first 42 minutes and 58% over 63 give some 54% in between.
        var spells = MatchSpells.Of(Log(), FullTime, ongoing: false);

        Assert.Equal((60, 54), (spells[0].For!.Possession!.Value, spells[1].For!.Possession!.Value));
    }

    [Fact]
    public void The_spell_being_played_is_kept_however_short()
    {
        var spells = MatchSpells.Of(Log(), Mark("88:10", 0, goalsFor: 2, xg: 2.0, shots: 14, possession: 57), ongoing: true);

        var last = spells[^1];
        Assert.Equal(("87:00", "88:10", true, "Defensive"), (last.From!, last.To!, last.Ongoing, last.Mentality!));
    }

    [Fact]
    public void A_watch_that_stopped_before_the_end_leaves_its_last_spell_without_numbers()
    {
        var spells = MatchSpells.Of(Log(), new MatchMark { Clock = "89:30" }, ongoing: false);

        Assert.Null(spells[^1].For);
        Assert.NotNull(spells[0].For);
    }

    private static TacticalChange Change(string clock, TacticalSetting setting, string? from, string? to)
    {
        return new TacticalChange { Clock = clock, Setting = setting, From = from, To = to };
    }

    private static MatchMark Mark(string clock, int changes, int goalsFor, double xg, int shots, int possession)
    {
        return new MatchMark
        {
            Clock = clock,
            ChangeCount = changes,
            Numbers = new MatchNumbers
            {
                GoalsFor = goalsFor,
                GoalsAgainst = 0,
                For = new TeamMatchStats { ExpectedGoals = xg, Shots = shots, Possession = possession },
                Against = new TeamMatchStats { ExpectedGoals = 0.1, Shots = 2, Possession = 100 - possession }
            }
        };
    }
}
