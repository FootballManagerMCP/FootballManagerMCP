using System.Text.Json;
using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Application.ResultErrors;
using FootballManager.Application.Services;
using FootballManager.Domain.Matches;
using FootballManager.Infrastructure.Dtos.Matches;
using FootballManager.Infrastructure.Mappings;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace FootballManager.Tests;

public class MatchChartsTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    // As the plugin sends them, cut to two players.
    private const string PositionMap = """
        {
          "CombinedPlayerData": [
            { "AveragePosition": { "XaxisData": 0, "YaxisData": -41.2 }, "player": { "$ref": "Person", "index": 10 }, "SquadNumber": 1 },
            { "AveragePosition": { "XaxisData": 16.75, "YaxisData": 0 }, "player": { "$ref": "Person", "index": 20 }, "SquadNumber": 24 }
          ],
          "InPossessionPlayerData": [
            { "AveragePosition": { "XaxisData": 16.75, "YaxisData": 25.75 }, "player": { "$ref": "Person", "index": 20 }, "SquadNumber": 24 }
          ],
          "OutOfPossessionPlayerData": null,
          "TeamMatchVisualisationData": { "PitchLength": 103, "PitchWidth": 67 }
        }
        """;

    private const string PassMap = """
        {
          "SubjectTeamPlayerData": [
            {
              "PassCombinations": [
                { "PassMapSize": 0.1111111119389534, "player": { "$ref": "Person", "index": 20 } },
                { "PassMapSize": 1, "player": { "$ref": "Person", "index": 99 } }
              ],
              "PassCompletionPercentage": 81,
              "PlayerMatchData": { "player": { "$ref": "Person", "index": 10 }, "SquadNumber": 1 },
              "TotalPassCombinations": 28
            },
            {
              "PassCombinations": [{ "PassMapSize": 1, "player": { "$ref": "Person", "index": 10 } }],
              "PassCompletionPercentage": 86,
              "PlayerMatchData": { "player": { "$ref": "Person", "index": 20 }, "SquadNumber": 24 },
              "TotalPassCombinations": 73
            }
          ]
        }
        """;

    private static readonly Dictionary<int, BridgeMatchPersonDto> People = new()
    {
        [10] = new BridgeMatchPersonDto { Id = 1000, Name = "Robert Sánchez" },
        [20] = new BridgeMatchPersonDto { Id = 2000, Name = "Reece James" }
    };

    private readonly IMatchesGameClient _game = Substitute.For<IMatchesGameClient>();
    private readonly MatchesService _matches;

    public MatchChartsTests()
    {
        _matches = new MatchesService(
            _game, Substitute.For<ILiveMatchGameClient>(), Substitute.For<IMatchTacticWatcher>(), Substitute.For<ITacticLogStore>());
    }

    [Fact]
    public void Positions_come_in_percent_of_the_pitch_from_the_teams_left_and_own_goal()
    {
        var players = Charts().Players!;

        Assert.Equal((50, 10), (players[0].Average!.X, players[0].Average!.Y));
        Assert.Equal((75, 50), (players[1].Average!.X, players[1].Average!.Y));
        Assert.Equal((75, 75), (players[1].InPossession!.X, players[1].InPossession!.Y));
        Assert.Null(players[0].InPossession);
        Assert.Null(players[1].OutOfPossession);
    }

    [Fact]
    public void Players_are_named_with_their_passing()
    {
        var james = Charts().Players![1];

        Assert.Equal((2000, "Reece James", 24, 73, 86), (james.PlayerId, james.Name, james.SquadNumber, james.Passes, james.PassCompletion));
    }

    [Fact]
    public void Pass_links_go_by_squad_number_strongest_first_and_leave_out_players_not_on_the_map()
    {
        var links = Charts().PassLinks!;

        Assert.Equal([(24, 1, 100), (1, 24, 11)], links.Select(link => (link.From, link.To, link.Strength)));
    }

    [Fact]
    public void An_older_match_keeps_only_its_action_zones()
    {
        var zones = new BridgeTeamActionZonesDto { DefensiveThirdPossession = 14, MiddleThirdPossession = 25, FinalThirdPossession = 5 };

        var charts = MatchChartsMapping.Team(zones, passMap: null, positions: null, People);

        Assert.Equal((14, 25, 5), (charts.ActionZones!.DefensiveThird, charts.ActionZones.MiddleThird, charts.ActionZones.FinalThird));
        Assert.Null(charts.Players);
        Assert.Null(charts.PassLinks);
    }

    [Fact]
    public void Heat_reads_from_the_opponents_goal_down_and_from_left_to_right()
    {
        // 65 columns across the pitch, 100 cells along it, as the game sends them.
        var columns = Enumerable.Range(0, 65).Select(_ => new double[100].ToList()).ToList();
        columns[0][99] = 0.3;
        columns[64][0] = 0.9;

        var heat = MatchChartsMapping.Heat(new BridgeHeatMapDto { SubjectTeamPlayerData = columns })!;

        Assert.Equal(MatchChartsMapping.HeatMapRows, heat.Count);
        Assert.All(heat, row => Assert.Equal(MatchChartsMapping.HeatMapColumns, row.Count));
        Assert.Equal(25, heat[0][0]);
        Assert.Equal(75, heat[9][4]);
        Assert.Equal(100, heat.Sum(row => row.Sum()));
    }

    [Fact]
    public void No_heat_gives_no_map()
    {
        Assert.Null(MatchChartsMapping.Heat(null));
        Assert.Null(MatchChartsMapping.Heat(new BridgeHeatMapDto { SubjectTeamPlayerData = [[0, 0], [0, 0]] }));
    }

    [Fact]
    public async Task A_date_that_cant_be_read_is_invalid()
    {
        Assert.True((await _matches.GetMatchChartsAsync("19/12/2026")).HasError<ValidationError>());
    }

    [Fact]
    public async Task No_match_that_day_is_not_found()
    {
        _game.GetMatchChartsAsync(Arg.Any<DateOnly>(), Arg.Any<int?>(), Arg.Any<CancellationToken>()).Returns((MatchCharts?)null);

        Assert.True((await _matches.GetMatchChartsAsync("2026-12-19")).HasError<EntityDoesNotExistError>());
    }

    [Fact]
    public async Task A_missing_heat_map_is_not_found_only_when_asked_for()
    {
        _game.GetMatchChartsAsync(Arg.Any<DateOnly>(), Arg.Any<int?>(), Arg.Any<CancellationToken>())
            .Returns(new MatchCharts { Summary = new MatchSummary { Home = new MatchSide { TeamName = "Chelsea" }, Away = new MatchSide { TeamName = "Aston Villa" } } });

        Assert.True((await _matches.GetMatchChartsAsync("2026-12-19")).IsSuccess);
        Assert.True((await _matches.GetMatchChartsAsync("2026-12-19", playerId: 2000)).HasError<EntityDoesNotExistError>());
    }

    [Fact]
    public async Task A_game_that_doesnt_answer_is_unavailable()
    {
        _game.GetMatchChartsAsync(Arg.Any<DateOnly>(), Arg.Any<int?>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new GameUnavailableException("closed"));

        Assert.True((await _matches.GetMatchChartsAsync("2026-12-19")).HasError<GameUnavailableError>());
    }

    private static TeamCharts Charts()
    {
        return MatchChartsMapping.Team(
            zones: null,
            JsonSerializer.Deserialize<BridgePassMapDto>(PassMap, Json),
            JsonSerializer.Deserialize<BridgeAveragePositionMapDto>(PositionMap, Json),
            People);
    }
}
