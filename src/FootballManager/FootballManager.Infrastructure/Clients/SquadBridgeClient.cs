using FootballManager.Application.Interfaces;
using FootballManager.Domain.Players;
using FootballManager.Infrastructure.Constants;
using FootballManager.Infrastructure.Dtos;
using FootballManager.Infrastructure.Dtos.Players;
using FootballManager.Infrastructure.Mappings;
using Mapster;

namespace FootballManager.Infrastructure.Clients;

// Reads the squad through the MCPFM plugin. Which paths make up a player lives here, so new fields never need a plugin
// release.
internal sealed class SquadBridgeClient(GameBridge bridge, GameVocabulary vocabulary) : ISquadGameClient
{
    public async Task<Squad> GetSquadAsync(
        IReadOnlyCollection<AttributeDefinition> attributes,
        bool includeAbility,
        bool includeStats,
        bool includeContract,
        CancellationToken cancellationToken = default)
    {
        var humanTask = bridge.GetRecordAsync<BridgeHumanDto>(
            BridgeQuery.FromHuman().Props([GameConstants.TeamName, GameConstants.ClubId]), cancellationToken);

        var statusKeysTask = vocabulary.StatusKeysAsync(cancellationToken);
        var ineligibilityKeysTask = vocabulary.IneligibilityKeysAsync(cancellationToken);
        var squadTask = bridge.GetSquadAsync<BridgePlayerDto>(
            PlayerPaths(attributes, includeAbility, includeStats), cancellationToken);
        var registrationTask = bridge.GetListAsync<BridgeSquadRegistrationDto>(
            BridgeQuery.FromHuman()
                .List(GameConstants.SquadRegistrationComps)
                .WithHumanAndTeam()
                .Props(GameConstants.RegistrationProperties),
            cancellationToken,
            gapsExpected: true);

        await Task.WhenAll(humanTask, statusKeysTask, ineligibilityKeysTask, squadTask, registrationTask);

        var human = await humanTask;
        var squad = await squadTask;
        var registrationComps = (await registrationTask).Items.Select(item => item.Values).ToList();

        var players = squad.Items
            .Select(p => p.Values)
            .ToList()
            .BuildAdapter()
            .AddParameters(MappingConfig.StatusKeysParameter, await statusKeysTask)
            .AddParameters(MappingConfig.IneligibilityKeysParameter, await ineligibilityKeysTask)
            .AdaptToType<List<Player>>();

        EnrichOwnershipAndRegistrations(human.Values.ClubId, squad.Items, players, registrationComps);

        if (includeContract)
        {
            await AddContractsAsync(players, cancellationToken);
        }

        return new Squad
        {
            TeamName = human.Values.TeamName ?? string.Empty,
            Players = players,
            Registrations = registrationComps.Adapt<List<CompetitionRegistration>>()
        };
    }

    private static void EnrichOwnershipAndRegistrations(
        int? ownClubId,
        List<BridgeRecordDto<BridgePlayerDto>> items,
        List<Player> players,
        List<BridgeSquadRegistrationDto> registrationComps)
    {
        var compSets = registrationComps
            .Select(comp => (
                Id: comp.CompetitionId ?? 0,
                Name: comp.CompetitionName ?? string.Empty,
                Registered: (comp.RegisteredPlayers ?? []).Where(r => r.Index is not null).Select(r => r.Index!.Value).ToHashSet(),
                Unregistered: (comp.UnregisteredPlayers ?? []).Where(r => r.Index is not null).Select(r => r.Index!.Value).ToHashSet()))
            .ToList();

        for (var i = 0; i < players.Count && i < items.Count; i++)
        {
            var dto = items[i].Values;
            var player = players[i];
            var isDifferentClub = ownClubId is > 0 && dto.ClubId is > 0 && dto.ClubId != ownClubId;

            if (isDifferentClub)
            {
                player.Club = dto.Club;
            }

            if (dto.LoanIsValid == true)
            {
                player.IsLoanedOut = isDifferentClub;
                player.IsOnLoanIn = !isDifferentClub;
            }

            if (items[i].Source?.Index is not { } sourceIndex)
            {
                continue;
            }

            foreach (var comp in compSets)
            {
                RegistrationStatus? status = comp.Registered.Contains(sourceIndex)
                    ? RegistrationStatus.Registered
                    : comp.Unregistered.Contains(sourceIndex)
                        ? RegistrationStatus.Unregistered
                        : !isDifferentClub && !player.IsLoanedOut && player.TrialUntil is null
                            ? RegistrationStatus.Exempt
                            : null;

                if (status is { } resolved)
                {
                    player.Registrations.Add(new PlayerRegistration
                    {
                        CompetitionId = comp.Id,
                        Competition = comp.Name,
                        Status = resolved
                    });
                }
            }
        }
    }

    // The contracts come in a read of their own, matched to the players by id: they'd otherwise mix with the attribute
    // bounds a player's record collects by name.
    private async Task AddContractsAsync(List<Player> players, CancellationToken cancellationToken)
    {
        var contracts = (await bridge.GetSquadAsync<BridgeSquadContractDto>(
                ContractConstants.SquadProperties, cancellationToken, gapsExpected: true))
            .Items
            .Select(item => item.Values)
            .Where(contract => contract.Id is not null)
            .DistinctBy(contract => contract.Id)
            .ToDictionary(contract => contract.Id!.Value);

        foreach (var player in players)
        {
            if (contracts.TryGetValue(player.Id, out var contract))
            {
                contract.Adapt(player);
            }
        }
    }

    private static List<string> PlayerPaths(
        IReadOnlyCollection<AttributeDefinition> attributes, bool includeAbility, bool includeStats)
    {
        var paths = new List<string>(GameConstants.PlayerBasics)
        {
            GameConstants.TrialIsValid,
            GameConstants.TrialEndDate,
            GameConstants.ClubName,
            GameConstants.ClubId,
            ContractConstants.ContractClub,
            ContractConstants.LoanIsValid,
            ContractConstants.LoanEndDate,
            GameConstants.BansOverview
        };

        foreach (var attribute in attributes)
        {
            paths.Add(GameConstants.AttributeMin(attribute));
            paths.Add(GameConstants.AttributeMax(attribute));
        }

        if (includeAbility)
        {
            paths.Add(GameConstants.CurrentAbility);
            paths.Add(GameConstants.PotentialAbility);
        }

        if (includeStats)
        {
            paths.AddRange(GameConstants.PlayerSeasonStats);
        }

        return paths;
    }
}
