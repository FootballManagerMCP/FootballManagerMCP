using System.Text.Json;
using FootballManager.Application.Interfaces;
using FootballManager.Application.ResultErrors;
using FootballManager.Application.Services;
using FootballManager.Domain.Staff;
using FootballManager.Infrastructure.Dtos.Staff;
using Mapster;
using NSubstitute;

namespace FootballManager.Tests;

public class StaffSearchTests
{
    private static readonly StaffSearchFilters Current = new(
        StaffSearchRole.Scout, StaffEmployment.Unemployed, new StaffInterest(true, false, false));

    private readonly IStaffSearchGameClient _client = Substitute.For<IStaffSearchGameClient>();
    private readonly StaffSearchService _service;

    public StaffSearchTests()
    {
        _client.ReadSearchAsync(default).Returns(new StaffSearchState(Current, 101));
        _service = new StaffSearchService(_client);
    }

    [Fact]
    public async Task Preview_preserves_omitted_options_and_does_not_read_candidates_or_write()
    {
        var result = await _service.RunAsync(new StaffSearchCriteria
        {
            Employment = "Any", YouthTeam = true, Role = "fitnessCoach"
        }, false);

        var plan = result.Value;
        Assert.Equal(Current, plan.Before);
        Assert.Equal(StaffSearchRole.FitnessCoach, plan.Planned.Role);
        Assert.Equal(StaffEmployment.Any, plan.Planned.Employment);
        Assert.Equal(new StaffInterest(true, false, true), plan.Planned.Interest);
        Assert.False(plan.Applied);
        Assert.Null(plan.Matching);
        Assert.Null(plan.Candidates);
        Assert.Single(_client.ReceivedCalls());
    }

    [Theory]
    [InlineData("14", "Age", 10, 1)]
    [InlineData("ChiefScout", "Age", 10, 1)]
    [InlineData("Scout", "Unknown", 10, 1)]
    [InlineData("Scout", "Age", 21, 1)]
    [InlineData("Scout", "Age", 0, 1)]
    [InlineData("Scout", "Age", 10, 101)]
    public async Task Rejects_invalid_input_before_writing(string role, string sort, int minimum, int limit)
    {
        var result = await _service.RunAsync(new StaffSearchCriteria
        {
            Role = role, SortBy = sort, Limit = limit, MinimumAttributes = new() { ["Authority"] = minimum }
        }, true);

        Assert.True(result.HasError<ValidationError>());
        Assert.Single(_client.ReceivedCalls());
    }

    [Fact]
    public async Task Applies_all_minima_then_global_order_then_pagination()
    {
        var rows = Enumerable.Range(1, 101).Select(id => new StaffCandidate { Id = id }).ToList();
        rows[0].Attributes = new() { ["Fitness"] = 20 };
        rows[1].Attributes = new() { ["Fitness"] = 10, ["Motivating"] = 12 };
        rows[2].Attributes = new() { ["Fitness"] = 13, ["Motivating"] = 9 };
        rows[100].Attributes = new() { ["Fitness"] = 17, ["Motivating"] = 10 };
        _client.ReadPageAsync(0, 100, 101, default).Returns(rows[..100]);
        _client.ReadPageAsync(100, 1, 101, default).Returns(rows[100..]);

        var criteria = new StaffSearchCriteria
        {
            SortBy = "fitness", MinimumAttributes = new() { ["fitness"] = 10, ["motivating"] = 10 }, Limit = 1
        };
        var first = await _service.ResultsAsync(criteria);
        Assert.Equal(2, first.Value.Matching);
        Assert.Equal(101, Assert.Single(first.Value.Candidates!).Id);
        criteria.Offset = 1;
        var second = await _service.ResultsAsync(criteria);
        Assert.Equal(2, Assert.Single(second.Value.Candidates!).Id);
        await _client.DidNotReceiveWithAnyArgs().ApplyAsync(Current, default);
    }

    [Fact]
    public async Task Reports_the_game_cap_and_fetches_only_the_requested_page_without_local_filters()
    {
        var filters = Current with { Employment = StaffEmployment.Any };
        _client.ApplyAsync(filters, default).Returns(new StaffSearchState(filters, 20150));
        _client.ReadPageAsync(9999, 1, 10000, default).Returns([new StaffCandidate { Id = 42 }]);
        var result = await _service.RunAsync(new StaffSearchCriteria { Employment = "Any", Offset = 9999 }, true);
        Assert.True(result.Value.Truncated);
        Assert.Equal(20150, result.Value.PeopleFound);
        Assert.Equal(10000, result.Value.Matching);
        Assert.Equal(42, Assert.Single(result.Value.Candidates!).Id);
    }

    [Fact]
    public async Task Rejects_changed_search_instead_of_combining_different_pages()
    {
        _client.ReadPageAsync(0, 100, 101, default).Returns(
            Enumerable.Range(1, 100).Select(id => new StaffCandidate { Id = id }).ToList());
        _client.ReadPageAsync(100, 1, 101, default).Returns([new StaffCandidate { Id = 50 }]);
        var result = await _service.ResultsAsync(new StaffSearchCriteria { SortBy = "Wage" });
        Assert.True(result.HasError<GameUnavailableError>());
    }

    [Fact]
    public void Maps_only_visible_valid_ratings_and_omits_blank_contracts()
    {
        var config = new TypeAdapterConfig();
        new Infrastructure.Mappings.MappingConfig().Register(config);
        var row = JsonSerializer.Deserialize<BridgeStaffCandidateDto>("""
            {
                "UniqueId":42, "JobString":"Préparateur physique", "CanViewNonPlayerAttributes":true,
                "CoachingFitnessAttribute.PropertyValue":16, "WorkingWithYoungsterAttribute.PropertyValue":15,
                "GoalkeepingCoachingAttribute.PropertyValue":0, "AuthorityAttribute.PropertyValue":null,
                "ContextContractWeeklyWage":{"PropertyValue":0,"DisplayValue":"N/A"},
                "FullContract.EndDate":"1900-01-02", "FullContract.HasEndDate":false
            }
            """)!;
        var candidate = row.Adapt<StaffCandidate>(config);
        Assert.Equal(2, candidate.Attributes.Count);
        Assert.Equal(16, candidate.Attributes["Fitness"]);
        Assert.Equal(15, candidate.Attributes["WorkingWithYoungsters"]);
        Assert.Equal("Préparateur physique", candidate.Job);
        Assert.Null(candidate.ContractEnd);
        Assert.Null(candidate.WeeklyWageGbp);
        Assert.Null(candidate.Wage);
        row.CanViewNonPlayerAttributes = false;
        Assert.Empty(row.Adapt<StaffCandidate>(config).Attributes);
    }
}
