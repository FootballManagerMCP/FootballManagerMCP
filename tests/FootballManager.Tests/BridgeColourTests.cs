using FootballManager.Plugin.Data;
using System.Text.Json;

namespace FootballManager.Tests;

public class BridgeColourTests
{
    [Fact]
    public void ClubColoursPreserveBytes()
    {
        var colour = JsonSerializer.SerializeToElement(BridgeColour.FromBytes(8, 24, 255, 0));
        Assert.Equal("UnityEngine.Color32", colour.GetProperty("$type").GetString());
        Assert.Equal("#0818FF", colour.GetProperty("hex").GetString());
        Assert.Equal(8, colour.GetProperty("r").GetInt32());
        Assert.Equal(24, colour.GetProperty("g").GetInt32());
        Assert.Equal(255, colour.GetProperty("b").GetInt32());
        Assert.Equal(0, colour.GetProperty("a").GetInt32());
    }

    [Fact]
    public void HighlightsClampAndRound()
    {
        var colour = JsonSerializer.SerializeToElement(BridgeColour.FromFloats(-1, .5f, 2, 1));
        Assert.Equal("UnityEngine.Color", colour.GetProperty("$type").GetString());
        Assert.Equal("#0080FF", colour.GetProperty("hex").GetString());
        Assert.Equal(255, colour.GetProperty("a").GetInt32());
    }

    [Fact]
    public void AlphaIsIndependentOfRgb()
    {
        var colour = JsonSerializer.SerializeToElement(BridgeColour.FromFloats(1, 0, 0, .25f));
        Assert.Equal("#FF0000", colour.GetProperty("hex").GetString());
        Assert.Equal(64, colour.GetProperty("a").GetInt32());
    }

    [Fact]
    public void InvalidChannelsReturnNull()
    {
        Assert.Null(BridgeColour.FromFloats(float.NaN, 0, 0, 1));
        Assert.Null(BridgeColour.FromFloats(0, 0, 0, float.PositiveInfinity));
    }
}
