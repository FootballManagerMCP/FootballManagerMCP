using FootballManager.Infrastructure.Dtos.Teams;
using FootballManager.Infrastructure.Mappings;

namespace FootballManager.Tests;

public class GoalAnalysisMappingTests
{
    [Fact]
    public void Goal_times_get_minute_labels_in_match_order()
    {
        var pattern = GoalAnalysisMapping.Pattern(new BridgeGoalDataDto
        {
            GoalTimes = new Dictionary<string, BridgeDisplayValueDto>
            {
                ["NinetyPlusMinutes"] = new() { DisplayValue = 2 },
                ["OneToFifteenMinutes"] = new() { DisplayValue = 8 }
            }
        }, assists: null);

        Assert.Equal(["1-15", "90+"], pattern.ByMinute.Keys);
        Assert.Equal(8, pattern.ByMinute["1-15"]);
    }

    [Fact]
    public void Shot_locations_lose_their_prefix()
    {
        var pattern = GoalAnalysisMapping.Pattern(new BridgeGoalDataDto
        {
            ShotLocationPitch = new Dictionary<string, BridgeShotLocationDto>
            {
                ["LocationSixYardBox"] = new() { SubjectStatValue = 21 }
            }
        }, assists: null);

        Assert.Equal(21, pattern.ByShotLocation["SixYardBox"]);
    }

    [Fact]
    public void Placeholder_notes_are_dropped()
    {
        var pattern = GoalAnalysisMapping.Pattern(
            new BridgeGoalDataDto { SummaryStrings = ["No data to show"] },
            new BridgeAssistDataDto { SummaryStrings = ["24 of a total of 57 assists came from crosses."] });

        Assert.Equal(["24 of a total of 57 assists came from crosses."], pattern.Notes);
    }

    [Fact]
    public void Assists_lose_their_prefix_and_keep_types()
    {
        var pattern = GoalAnalysisMapping.Pattern(null, new BridgeAssistDataDto
        {
            AssistLocations = new Dictionary<string, double> { ["AssistLocationOwnHalf"] = 6 },
            AssistTypeDataList = [new BridgeLabelCountDto { DisplayValue = "Cross", PropertyValue = 24 }]
        });

        Assert.Equal(6, pattern.AssistsByLocation["OwnHalf"]);
        Assert.Equal(24, pattern.AssistsByType["Cross"]);
    }
}
