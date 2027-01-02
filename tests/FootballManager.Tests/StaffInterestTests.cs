using System.Text.Json;
using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Application.Services;
using FootballManager.Domain.Staff;
using FootballManager.Infrastructure.Clients;
using FootballManager.Infrastructure.Dtos.Staff;
using NSubstitute;

namespace FootballManager.Tests;

public class StaffInterestTests
{
    private static readonly StaffInterest First = new(true, false, false);
    private static readonly StaffInterest Youth = new(false, false, true);

    [Fact]
    public void Reads_the_shared_id_options_by_type_in_any_order()
    {
        var dto = JsonSerializer.Deserialize<BridgeStaffInterestDto>("""
            {
                "PersonListCount": 1273,
                "PersonFilter.FilterExcludeOptionsList": [
                    {"ID":1886285926,"Type":4,"Name":"Jeunes","PropertyValue":false},
                    {"ID":1886285926,"Type":1,"Name":"Équipe première","PropertyValue":true},
                    {"ID":1886285926,"Type":3,"Name":"Réserve","PropertyValue":false}
                ]
            }
            """);

        Assert.Equal(new StaffInterestState(First, 1273), StaffInterestBridgeClient.Decode(dto!));
    }

    [Theory]
    [InlineData(3, false)]
    [InlineData(5, false)]
    [InlineData(4, null)]
    public void Rejects_duplicate_unknown_or_unanswered_options(int type, bool? selected)
    {
        var dto = new BridgeStaffInterestDto
        {
            PersonListCount = 0,
            Options =
            [
                new() { Type = 1, PropertyValue = true },
                new() { Type = 3, PropertyValue = false },
                new() { Type = type, PropertyValue = selected }
            ]
        };

        Assert.Throws<GameUnavailableException>(() => StaffInterestBridgeClient.Decode(dto));
    }

    [Fact]
    public void Selects_new_teams_before_deselecting_and_skips_unchanged_teams()
    {
        Assert.Equal([4, 1], StaffInterestBridgeClient.Changes(First, Youth));
        Assert.Equal([3, 4], StaffInterestBridgeClient.Changes(First, new StaffInterest(true, true, true)));
        Assert.Empty(StaffInterestBridgeClient.Changes(Youth, Youth));
    }

    [Fact]
    public async Task Dry_run_reads_the_current_search_without_applying_the_plan()
    {
        var client = Substitute.For<IStaffInterestGameClient>();
        var before = new StaffInterestState(First, 1273);
        client.GetAsync(default).Returns(before);

        var result = await new StaffInterestService(client).RunAsync(Youth, false, default);

        Assert.Equal(before, result.Value);
        await client.DidNotReceiveWithAnyArgs().SetAsync(Youth, default);
    }

    [Fact]
    public async Task Apply_returns_the_verified_selection_and_count()
    {
        var client = Substitute.For<IStaffInterestGameClient>();
        var after = new StaffInterestState(Youth, 0);
        client.SetAsync(Youth, default).Returns(after);

        var result = await new StaffInterestService(client).RunAsync(Youth, true, default);

        Assert.Equal(after, result.Value);
    }
}
