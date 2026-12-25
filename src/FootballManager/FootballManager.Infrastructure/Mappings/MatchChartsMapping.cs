using FootballManager.Domain.Matches;
using FootballManager.Infrastructure.Dtos.Matches;

namespace FootballManager.Infrastructure.Mappings;

// The Data Hub's match charts as the domain's: places in percent of the pitch, links by squad number, heat in a coarse grid.
internal static class MatchChartsMapping
{
    public const int HeatMapRows = 10;
    public const int HeatMapColumns = 5;

    private const int Percent = 100;

    public static TeamCharts Team(
        BridgeTeamActionZonesDto? zones,
        BridgePassMapDto? passMap,
        BridgeAveragePositionMapDto? positions,
        IReadOnlyDictionary<int, BridgeMatchPersonDto> people)
    {
        return new TeamCharts
        {
            ActionZones = zones is null ? null : new PossessionZones
            {
                DefensiveThird = zones.DefensiveThirdPossession,
                MiddleThird = zones.MiddleThirdPossession,
                FinalThird = zones.FinalThirdPossession
            },
            Players = Players(passMap, positions, people),
            PassLinks = Links(passMap)
        };
    }

    // Rows from the opponent's goal down to the player's own, columns from his left to his right, as the pitch is read;
    // each cell its share of the map's heat in percent.
    public static List<List<int>>? Heat(BridgeHeatMapDto? map)
    {
        var columns = map?.SubjectTeamPlayerData;

        if (columns is not { Count: > 0 } || columns[0].Count == 0)
        {
            return null;
        }

        var heat = new double[HeatMapRows, HeatMapColumns];

        for (var x = 0; x < columns.Count; x++)
        {
            for (var y = 0; y < columns[x].Count; y++)
            {
                heat[HeatMapRows - 1 - (y * HeatMapRows / columns[x].Count), x * HeatMapColumns / columns.Count] += columns[x][y];
            }
        }

        var total = heat.Cast<double>().Sum();

        return total <= 0
            ? null
            : Enumerable.Range(0, HeatMapRows)
                .Select(row => Enumerable.Range(0, HeatMapColumns).Select(column => Round(heat[row, column] / total)).ToList())
                .ToList();
    }

    private static List<ChartPlayer>? Players(
        BridgePassMapDto? passMap, BridgeAveragePositionMapDto? positions, IReadOnlyDictionary<int, BridgeMatchPersonDto> people)
    {
        if (positions?.CombinedPlayerData is not { Count: > 0 } combined)
        {
            return null;
        }

        var pitch = positions.TeamMatchVisualisationData;
        var withBall = ByPerson(positions.InPossessionPlayerData);
        var withoutBall = ByPerson(positions.OutOfPossessionPlayerData);
        var passing = (passMap?.SubjectTeamPlayerData ?? [])
            .Where(player => player.PlayerMatchData?.Player?.Index is not null)
            .ToDictionary(player => player.PlayerMatchData!.Player!.Index!.Value);

        return combined.Select(player =>
        {
            var index = player.Player?.Index ?? -1;
            var person = people.GetValueOrDefault(index);
            var passes = passing.GetValueOrDefault(index);

            return new ChartPlayer
            {
                PlayerId = person?.Id,
                Name = person?.Name,
                SquadNumber = player.SquadNumber,
                Average = Point(player, pitch),
                InPossession = Point(withBall.GetValueOrDefault(index), pitch),
                OutOfPossession = Point(withoutBall.GetValueOrDefault(index), pitch),
                Passes = passes?.TotalPassCombinations,
                PassCompletion = passes?.PassCompletionPercentage
            };
        }).ToList();
    }

    private static List<PassLink>? Links(BridgePassMapDto? passMap)
    {
        if (passMap?.SubjectTeamPlayerData is not { Count: > 0 } players)
        {
            return null;
        }

        var numbers = players
            .Where(player => player.PlayerMatchData is { Player.Index: not null, SquadNumber: not null })
            .ToDictionary(player => player.PlayerMatchData!.Player!.Index!.Value, player => player.PlayerMatchData!.SquadNumber!.Value);

        return players
            .SelectMany(player => (player.PassCombinations ?? []).Select(link => (From: player.PlayerMatchData?.Player?.Index, Link: link)))
            .Where(pass => numbers.ContainsKey(pass.From ?? -1) && numbers.ContainsKey(pass.Link.Player?.Index ?? -1))
            .Select(pass => new PassLink
            {
                From = numbers[pass.From!.Value],
                To = numbers[pass.Link.Player!.Index!.Value],
                Strength = Round(pass.Link.PassMapSize ?? 0)
            })
            .OrderByDescending(link => link.Strength)
            .ToList();
    }

    private static Dictionary<int, BridgeChartPlayerDto> ByPerson(List<BridgeChartPlayerDto>? players)
    {
        return (players ?? []).Where(player => player.Player?.Index is not null).ToDictionary(player => player.Player!.Index!.Value);
    }

    private static PitchPoint? Point(BridgeChartPlayerDto? player, BridgePitchDto? pitch)
    {
        return player?.AveragePosition is { XaxisData: { } x, YaxisData: { } y } && pitch is { PitchWidth: > 0, PitchLength: > 0 }
            ? new PitchPoint { X = FromCentre(x, pitch.PitchWidth.Value), Y = FromCentre(y, pitch.PitchLength.Value) }
            : null;
    }

    private static int FromCentre(double distance, double size)
    {
        return Math.Clamp(Round((distance / size) + 0.5), 0, Percent);
    }

    private static int Round(double share)
    {
        return (int)Math.Round(share * Percent, MidpointRounding.AwayFromZero);
    }
}
