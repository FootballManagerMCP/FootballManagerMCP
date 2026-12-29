using FootballManager.Domain.Players;
using FootballManager.Infrastructure.Constants;
using FootballManager.Infrastructure.Dtos;
using FootballManager.Infrastructure.Dtos.Teams;
using Mapster;

namespace FootballManager.Infrastructure.Clients;

// The teams of the user's club, as the club lists them: the first team, then as many reserve and youth sides as it has.
// What each one is called is the game's text, so they're told apart by id and place.
internal static class ClubTeams
{
    public static async Task<List<ClubTeam>> ReadAsync(GameBridge bridge, CancellationToken cancellationToken)
    {
        var human = (await bridge.GetRecordAsync<BridgeHumanDto>(
            BridgeQuery.FromHuman().Props([GameConstants.TeamId, GameConstants.ClubId]), cancellationToken)).Values;

        // The manager of a national team only has no club.
        if (human.ClubId is not > 0)
        {
            return [];
        }

        var listed = await bridge.GetListAsync<BridgeTeamDto>(
            BridgeQuery.FromHuman().List(GameConstants.ClubTeams).Props([GameConstants.UniqueId, GameConstants.Name]), cancellationToken);

        var teams = new List<ClubTeam>();

        for (var i = 0; i < listed.Items.Count; i++)
        {
            if (listed.Items[i].Values is not { Id: > 0 } values)
            {
                continue;
            }

            var team = values.Adapt<ClubTeam>();
            team.Index = i;
            team.IsUsersTeam = team.Id == human.TeamId;
            teams.Add(team);
        }

        return teams;
    }
}
