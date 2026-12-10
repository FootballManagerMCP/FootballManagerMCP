using FootballManager.Api.Responses.Players;
using FootballManager.Domain.Players;
using FootballManager.Infrastructure.Dtos.Players;
using FootballManager.Infrastructure.Mappings;
using Mapster;

namespace FootballManager.Tests;

public class SquadAvailabilityMappingTests
{
    private readonly TypeAdapterConfig _config = new();

    public SquadAvailabilityMappingTests()
    {
        new Infrastructure.Mappings.MappingConfig().Register(_config);
        new Api.Mappings.MappingConfig().Register(_config);
    }

    [Fact]
    public void Maps_ineligibility_reason_when_status_flag_is_minus_one_and_drops_empty_placeholder()
    {
        var statusKeys = new Dictionary<long, string> { [14] = "FutureTransfer" };
        var ineligibilityKeys = new Dictionary<long, string> { [10] = "UnregisteredOutsideWindow" };

        var dto = new BridgePlayerDto
        {
            Id = 89069847,
            Name = "Max Cleworth",
            Statuses =
            [
                new BridgePlayerStatusDto { StatusFlag = 14, IneligibilityReason = 0, StatusTitleFull = "Transfer agreed", StatusReason = "Joining Middlesbrough" }
            ],
            TeamStatuses =
            [
                new BridgePlayerStatusDto { StatusFlag = -1, IneligibilityReason = 10, StatusTitleFull = "Unregistered", StatusReason = "Cannot be registered" },
                new BridgePlayerStatusDto { StatusFlag = -1, IneligibilityReason = 0, StatusTitleFull = "Invalid", StatusReason = "" },
                new BridgePlayerStatusDto { StatusFlag = 14, IneligibilityReason = 0, StatusTitleFull = "Transfer agreed", StatusReason = "Joining Middlesbrough" }
            ]
        };

        var player = dto.BuildAdapter(_config)
            .AddParameters(MappingConfig.StatusKeysParameter, statusKeys)
            .AddParameters(MappingConfig.IneligibilityKeysParameter, ineligibilityKeys)
            .AdaptToType<Player>();

        Assert.Equal(2, player.Statuses.Count);
        Assert.Contains(player.Statuses, s => s.Key == "FutureTransfer");
        Assert.Contains(player.Statuses, s => s.Key == "UnregisteredOutsideWindow" && s.Label == "Unregistered");
    }

    [Fact]
    public void Maps_summary_loan_and_bans_and_discipline_warnings_without_contract_read()
    {
        var dto = new BridgePlayerDto
        {
            Id = 29219115,
            Name = "Flavien-Enzo Boyomo",
            Club = "Levante",
            ContractClub = "Wrexham",
            LoanIsValid = true,
            LoanEndDate = "2029-07-01",
            BansOverview =
            [
                new BridgeBanOverviewDto
                {
                    BanScopeString = "FA Cup",
                    Reason = "2 yellow cards",
                    Name = "Suspended for 1 FA Cup match",
                    BanDuration = 1,
                    BanDurationString = "1 match",
                    BanIsActive = true
                },
                new BridgeBanOverviewDto
                {
                    BanScopeString = "Europe",
                    Name = "1 yellow card from 1-match ban",
                    BanIsActive = false,
                    BanCountCompleted = 3,
                    BanCountRemaining = 1,
                    BanCountTotal = 4,
                    BanTotalYellowCards = 3,
                    BanTotalRedCards = 0
                },
                new BridgeBanOverviewDto
                {
                    BanScopeString = "England",
                    Name = "5 yellow cards from 1-match ban",
                    BanIsActive = false,
                    BanCountCompleted = 0,
                    BanCountRemaining = 5,
                    BanCountTotal = 5,
                    BanTotalYellowCards = 0,
                    BanTotalRedCards = 0
                }
            ]
        };

        var player = dto.BuildAdapter(_config).AdaptToType<Player>();
        player.IsLoanedOut = true;
        player.Club = "Levante";
        player.Registrations =
        [
            new PlayerRegistration { CompetitionId = 1301394, Competition = "UEFA Champions League", Status = RegistrationStatus.Registered },
            new PlayerRegistration { CompetitionId = 11, Competition = "Premier League", Status = RegistrationStatus.Exempt }
        ];

        var response = player.BuildAdapter(_config).AdaptToType<PlayerResponse>();

        Assert.True(response.IsLoanedOut);
        Assert.Null(response.IsOnLoanIn);
        Assert.Equal("Levante", response.Club);
        Assert.Equal("Wrexham", response.Loan!.FromClub);
        Assert.Equal("Levante", response.Loan.ToClub);
        Assert.Equal("2029-07-01", response.Loan.EndDate);

        Assert.Single(response.Suspensions!);
        Assert.Equal("FA Cup", response.Suspensions![0].Scope);
        Assert.Equal(1, response.Suspensions[0].MatchesRemaining);

        Assert.Single(response.Discipline!);
        Assert.Equal("Europe", response.Discipline![0].Scope);
        Assert.Equal(3, response.Discipline[0].YellowCards);
        Assert.Equal(1, response.Discipline[0].CardsToNextBan);
        Assert.Equal("1 yellow card from 1-match ban", response.Discipline[0].Warning);

        Assert.Equal(2, response.Registrations!.Count);
        Assert.Equal("Registered", response.Registrations![0].Status);
        Assert.Equal("Exempt", response.Registrations[1].Status);
    }

    [Fact]
    public void Maps_competition_registration_and_omits_empty_lists_on_response()
    {
        var reg = new BridgeSquadRegistrationDto
        {
            CompetitionId = 11,
            CompetitionName = "Premier League",
            IsWindowOpen = false,
            RegistrationDaysLeft = "Reopens in 26 days",
            DeadlineDate = "1900-01-01",
            MaxSquadSize = 25,
            CurrentlyMeetsRule = true,
            RegisteredPlayersCount = 22,
            UnregisteredPlayersCount = 0
        };

        var mapped = reg.BuildAdapter(_config).AdaptToType<CompetitionRegistration>();
        Assert.Null(mapped.DeadlineDate);

        var squad = new Squad { TeamName = "Wrexham", Players = [new Player { Id = 1, Name = "Keeper" }] };
        var squadResponse = squad.BuildAdapter(_config).AdaptToType<SquadResponse>();

        Assert.Null(squadResponse.Registrations);
        Assert.Null(squadResponse.Players[0].IsLoanedOut);
        Assert.Null(squadResponse.Players[0].Registrations);
        Assert.Null(squadResponse.Players[0].Suspensions);
        Assert.Null(squadResponse.Players[0].Discipline);
    }
}
