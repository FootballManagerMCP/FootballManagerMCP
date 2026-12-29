using System.Web;
using FootballManager.Application.Exceptions;
using FootballManager.Application.ResultErrors;
using FootballManager.Application.Services;
using FootballManager.Domain.Players;
using FootballManager.Infrastructure.Clients;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace FootballManager.Tests;

// The reserves and youth sides: read as squads of their own, and picked from when the first team is short.
public class ClubTeamsTests
{
    public ClubTeamsTests()
    {
        SharedMappings.Register();
    }

    [Fact]
    public async Task The_first_teams_squad_names_the_clubs_teams()
    {
        var squad = await SquadAsync(new ClubTeamsHandler());

        Assert.Equal("United", squad.TeamName);
        Assert.Equal([1], squad.Players.Select(player => player.Id));
        Assert.Equal([(10, "United", true), (20, "United II", false), (30, "United U19", false)],
            squad.ClubTeams.Select(team => (team.Id, team.Name!, team.IsUsersTeam)));
    }

    [Fact]
    public async Task Another_team_is_read_by_its_id()
    {
        var squad = await SquadAsync(new ClubTeamsHandler(), teamId: 20);

        Assert.Equal("United II", squad.TeamName);
        Assert.Equal([2, 3], squad.Players.Select(player => player.Id));
    }

    [Fact]
    public async Task The_first_teams_own_id_reads_the_first_team()
    {
        var squad = await SquadAsync(new ClubTeamsHandler(), teamId: 10);

        Assert.Equal([1], squad.Players.Select(player => player.Id));
    }

    // Neither registered nor left out: for a reserve that doesn't mean they'd need no registration.
    [Fact]
    public async Task A_reserve_on_no_list_isnt_said_to_be_exempt()
    {
        var squad = await SquadAsync(new ClubTeamsHandler(), teamId: 20);

        Assert.Empty(squad.Players[0].Registrations);
        Assert.Equal(RegistrationStatus.Registered, Assert.Single(squad.Players[1].Registrations).Status);
    }

    [Fact]
    public async Task A_team_of_another_club_is_refused_with_the_clubs_own()
    {
        var result = await Squads(new ClubTeamsHandler()).GetSquadAsync(teamId: 99);

        var error = Assert.IsType<ValidationError>(Assert.Single(result.Errors));
        Assert.Contains("20 United II", Assert.Single(error.ErrorMessages));
    }

    [Fact]
    public async Task A_national_teams_manager_has_no_club_teams()
    {
        var game = new ClubTeamsHandler(clubId: null);

        var squad = await SquadAsync(game);

        Assert.Empty(squad.ClubTeams);
        Assert.DoesNotContain("Club.Teams", game.ListsRead);
    }

    [Fact]
    public async Task A_first_team_player_goes_into_the_eleven_with_the_plugins_pick()
    {
        var game = new ClubTeamsHandler();

        await Tactics(game).PickAsync(4, playerId: 1);

        Assert.StartsWith("?index=4&player=101&confirm=true", Assert.Single(game.Requests, request => request.AbsolutePath == "/pick").Query);
    }

    [Theory]
    [InlineData(4, 3, "Team.Club.Teams[1]", "@Players[1]", "Target:@Club.MainTeam.Tactic", 103)]
    [InlineData(14, 4, "Team.Club.Teams[2]", "@Players[0]", "Target:@Club.MainTeam.Tactic", 104)]
    [InlineData(14, 1, "Team", "@Players[0]", "Target:@Tactic", 101)]
    public async Task A_player_is_picked_from_the_team_they_are_in(
        int place, int playerId, string team, string record, string tactic, int databaseIndex)
    {
        var game = new ClubTeamsHandler();

        await Tactics(game).PickAsync(place, playerId);

        var sent = HttpUtility.ParseQueryString(Assert.Single(game.Requests, request => request.AbsolutePath == "/native").Query);
        var data = sent["data"];
        Assert.Equal((team, tactic), (sent["base"], sent["field"]));
        Assert.Contains($"\"player\":\"{record}\",\"PlayerTeamSelectionIndex\":-1,\"Index\":{databaseIndex}", data);
        Assert.Contains($"\"TeamSelectionIndex\":{place}", data);
        Assert.DoesNotContain(game.Requests, request => request.AbsolutePath == "/pick");
    }

    [Fact]
    public async Task Somebody_from_outside_the_club_cant_be_picked()
    {
        await Assert.ThrowsAsync<GameRejectedException>(() => Tactics(new ClubTeamsHandler()).PickAsync(14, playerId: 99));
    }

    private static async Task<Squad> SquadAsync(ClubTeamsHandler game, int? teamId = null)
    {
        return (await Squads(game).GetSquadAsync(teamId: teamId)).Value;
    }

    private static SquadService Squads(ClubTeamsHandler game)
    {
        var bridge = Bridge(game);
        return new SquadService(new SquadBridgeClient(bridge, new GameVocabulary(bridge)));
    }

    private static TacticEditorBridgeClient Tactics(ClubTeamsHandler game)
    {
        var bridge = Bridge(game);
        var vocabulary = new GameVocabulary(bridge);
        return new TacticEditorBridgeClient(
            bridge, vocabulary, new TeamInstructionReader(bridge, vocabulary), new PlayerInstructionReader(bridge, vocabulary));
    }

    private static GameBridge Bridge(ClubTeamsHandler game)
    {
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(GameBridge.HttpClientName)
            .Returns(_ => new HttpClient(game, disposeHandler: false) { BaseAddress = new Uri("http://localhost:5121") });

        return new GameBridge(factory, NullLogger<GameBridge>.Instance);
    }
}
