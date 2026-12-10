using FootballManager.Infrastructure.Clients;

namespace FootballManager.Tests;

public class SlotEffectivenessQueryTests
{
    // Since FM27 27.2.0 a slot's effectiveness answers only with a comparison period (the reports' trend arrows).
    private const string NoComparison = "ctx=TacticalEffectivenessComparisonPeriod:0";

    [Fact]
    public void Slot_effectiveness_is_read_with_no_comparison_period()
    {
        Assert.Contains(NoComparison, Uri.UnescapeDataString(TacticsBridgeClient.SlotEffectivenessQuery().ToString()));
    }

    [Fact]
    public void Slot_players_are_read_with_no_comparison_period()
    {
        Assert.Contains(NoComparison, Uri.UnescapeDataString(TacticsBridgeClient.SlotPlayersQuery(1).ToString()));
    }
}
