namespace FootballManager.Domain.Matches;

/// <summary>
/// Splits a watched match at the user's changes into spells, each with the score and both teams' numbers in it, so the
/// setups tried can be compared. A few minutes say nothing about a setup: a spell shorter than
/// <see cref="ShortestMinutes"/> joins the next one, its changes opening that one with its own, and a finished match's
/// last spell that short joins the one before, its changes then late in it.
/// </summary>
public static class MatchSpells
{
    public const double ShortestMinutes = 10;

    /// <param name="end">The match as it stands (or ended), closing the last spell.</param>
    /// <param name="ongoing">The match is still being played: its last spell isn't over, so it's kept however short.</param>
    public static List<MatchSpell> Of(MatchTacticLog log, MatchMark end, bool ongoing)
    {
        var stretches = new List<Stretch>();
        var seen = 0;

        for (var index = 0; index < log.Marks.Count; index++)
        {
            var mark = log.Marks[index];
            var opening = log.Changes.Skip(seen).Take(mark.ChangeCount).ToList();
            seen += mark.ChangeCount;
            stretches.Add(new Stretch(mark, index + 1 < log.Marks.Count ? log.Marks[index + 1] : end, opening, seen, []));
        }

        for (var index = 0; index < stretches.Count - 1;)
        {
            if (stretches[index].IsShort)
            {
                stretches[index + 1] = stretches[index + 1] with
                {
                    Start = stretches[index].Start,
                    Opening = [.. stretches[index].Opening, .. stretches[index + 1].Opening]
                };
                stretches.RemoveAt(index);
            }
            else
            {
                index++;
            }
        }

        if (!ongoing && stretches.Count > 1 && stretches[^1].IsShort)
        {
            stretches[^2] = stretches[^2] with { End = stretches[^1].End, Late = stretches[^1].Opening };
            stretches.RemoveAt(stretches.Count - 1);
        }

        return stretches.Select((stretch, index) => Spell(log, stretch, ongoing && index == stretches.Count - 1)).ToList();
    }

    private static MatchSpell Spell(MatchTacticLog log, Stretch stretch, bool ongoing)
    {
        var from = MatchClock.Minutes(stretch.Start.Clock);
        var to = MatchClock.Minutes(stretch.End.Clock);
        var (mentality, inPossession, outOfPossession) = SettingsAfter(log, stretch.Applied);
        var (start, end) = (stretch.Start.Numbers, stretch.End.Numbers);

        return new MatchSpell
        {
            From = stretch.Start.Clock,
            To = stretch.End.Clock,
            Minutes = stretch.Minutes,
            Ongoing = ongoing,
            Changes = stretch.Opening,
            LateChanges = stretch.Late,
            Mentality = mentality,
            InPossessionFormation = inPossession,
            OutOfPossessionFormation = outOfPossession,
            GoalsFor = Difference(start?.GoalsFor, end?.GoalsFor),
            GoalsAgainst = Difference(start?.GoalsAgainst, end?.GoalsAgainst),
            For = Between(start?.For, end?.For, from, to),
            Against = Between(start?.Against, end?.Against, from, to)
        };
    }

    // The mentality and formations once the first <paramref name="applied"/> changes were made.
    private static (string? Mentality, string? InPossession, string? OutOfPossession) SettingsAfter(MatchTacticLog log, int applied)
    {
        var (mentality, inPossession, outOfPossession) =
            (log.Start.Mentality, log.Start.InPossessionFormation, log.Start.OutOfPossessionFormation);

        foreach (var change in log.Changes.Take(applied))
        {
            switch (change.Setting)
            {
                case TacticalSetting.Mentality:
                    mentality = change.To;
                    break;
                case TacticalSetting.InPossessionFormation:
                    inPossession = change.To;
                    break;
                case TacticalSetting.OutOfPossessionFormation:
                    outOfPossession = change.To;
                    break;
            }
        }

        return (mentality, inPossession, outOfPossession);
    }

    // What adds up over a match splits by spell; a share of the ball is weighted by the minutes played at each end.
    private static TeamMatchStats? Between(TeamMatchStats? start, TeamMatchStats? end, double? from, double? to)
    {
        if (start is null || end is null)
        {
            return null;
        }

        return new TeamMatchStats
        {
            ExpectedGoals = Difference(start.ExpectedGoals, end.ExpectedGoals),
            NonPenaltyExpectedGoals = Difference(start.NonPenaltyExpectedGoals, end.NonPenaltyExpectedGoals),
            Possession = Possession(start.Possession, end.Possession, from, to),
            Shots = Difference(start.Shots, end.Shots),
            ShotsOnTarget = Difference(start.ShotsOnTarget, end.ShotsOnTarget),
            LongShots = Difference(start.LongShots, end.LongShots),
            ShotsHitWoodwork = Difference(start.ShotsHitWoodwork, end.ShotsHitWoodwork),
            ChancesCreated = Difference(start.ChancesCreated, end.ChancesCreated),
            Corners = Difference(start.Corners, end.Corners),
            Crosses = Difference(start.Crosses, end.Crosses),
            Passes = Difference(start.Passes, end.Passes),
            ProgressivePasses = Difference(start.ProgressivePasses, end.ProgressivePasses),
            FinalThirdPasses = Difference(start.FinalThirdPasses, end.FinalThirdPasses),
            Tackles = Difference(start.Tackles, end.Tackles),
            Headers = Difference(start.Headers, end.Headers),
            Offsides = Difference(start.Offsides, end.Offsides),
            Fouls = Difference(start.Fouls, end.Fouls),
            YellowCards = Difference(start.YellowCards, end.YellowCards),
            RedCards = Difference(start.RedCards, end.RedCards)
        };
    }

    private static int? Possession(int? start, int? end, double? from, double? to)
    {
        if (start is null || end is null || from is null || to is null || to - from <= 0)
        {
            return null;
        }

        var share = (end.Value * to.Value - start.Value * from.Value) / (to.Value - from.Value);
        return (int)Math.Round(Math.Clamp(share, 0, 100));
    }

    private static int? Difference(int? start, int? end)
    {
        return start is null || end is null ? null : end - start;
    }

    private static double? Difference(double? start, double? end)
    {
        return start is null || end is null ? null : end - start;
    }
}
