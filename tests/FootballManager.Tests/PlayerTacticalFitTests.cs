using System.Text.Json;
using FootballManager.Api.Responses.Players;
using FootballManager.Domain.Players;
using FootballManager.Infrastructure.Clients;
using FootballManager.Infrastructure.Constants;
using FootballManager.Infrastructure.Dtos.Players;
using Mapster;

namespace FootballManager.Tests;

public class PlayerTacticalFitTests
{
    private readonly TypeAdapterConfig _config = new();

    public PlayerTacticalFitTests()
    {
        new Infrastructure.Mappings.MappingConfig().Register(_config);
        new Api.Mappings.MappingConfig().Register(_config);
    }

    [Fact]
    public void Fit_is_asked_of_the_users_team_with_the_player_slot_and_no_comparison_period()
    {
        var place = new PlayerPlace(GameConstants.GameRoot, "Search.Results[0].RowData");

        var query = Uri.UnescapeDataString(PlayerProfileBridgeClient.TacticalFitQuery(place, 1).ToString());

        Assert.Contains("root=Human&", query);
        Assert.Contains("list=Team.TopTacticalEffectivenessListForPlayer", query);
        Assert.Contains("ref=Person:game/Search.Results[0].RowData", query);
        Assert.Contains("ctx=TacticIndex:1", query);
        Assert.Contains("ctx=TacticalEffectivenessComparisonPeriod:0", query);
    }

    [Fact]
    public void Fit_passes_the_contexts_the_players_list_needs()
    {
        var place = new PlayerPlace(
            GameConstants.HumanRoot, "HumanPersonSearch.PersonList[3]", ScoutingConstants.PlayerSearch);

        var query = Uri.UnescapeDataString(PlayerProfileBridgeClient.TacticalFitQuery(place, 0).ToString());

        Assert.Contains("ref=Person:Human/HumanPersonSearch.PersonList[3]", query);
        Assert.Contains("ctx=Type:1", query);
    }

    // As the game answered for Nico Schlotterbeck (FM27 27.2.1), whose scouting is incomplete.
    [Theory]
    [InlineData(62, 75, "62-75")]
    [InlineData(71, 71, "71")]
    public void Maps_the_games_answer_to_the_response(int min, int max, string expected)
    {
        var json = $$"""
            {
              "IpPositionAndRole.DisplayValue": "DCL (BCB)",
              "OopPositionAndRole.DisplayValue": "DCL (CB)",
              "TacticalEffectiveness.OverallEffectiveness": { "MinValue": {{min}}, "MaxValue": {{max}} }
            }
            """;
        var dto = JsonSerializer.Deserialize<BridgeTacticalFitDto>(json)!;

        var fit = dto.Adapt<PlayerTacticalFit>(_config);
        fit.Slot = 2;
        fit.Tactic = "4-2-3-1";
        var profile = new PlayerProfile { Name = "Nico Schlotterbeck", TacticalFit = [fit] };
        var response = Assert.Single(profile.Adapt<PlayerProfileResponse>(_config).TacticalFit!);

        Assert.Equal(2, response.Slot);
        Assert.Equal("4-2-3-1", response.Tactic);
        Assert.Equal("DCL (BCB)", response.InPossession);
        Assert.Equal("DCL (CB)", response.OutOfPossession);
        Assert.Equal(expected, response.Effectiveness);
    }

    [Fact]
    public void Leaves_the_fit_out_when_the_game_gave_none()
    {
        var response = new PlayerProfile { Name = "Unknown" }.Adapt<PlayerProfileResponse>(_config);

        Assert.Null(response.TacticalFit);
    }
}
