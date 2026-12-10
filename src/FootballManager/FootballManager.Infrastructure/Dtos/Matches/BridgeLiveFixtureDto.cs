using System.Text.Json.Serialization;
using FootballManager.Infrastructure.Constants;

namespace FootballManager.Infrastructure.Dtos.Matches;

/// <summary>The match being played as the match screen holds it: whether it's live, when, in what, who plays, the clock.</summary>
internal sealed class BridgeLiveFixtureDto
{
    /// <summary>"49:25".</summary>
    [JsonPropertyName(LiveMatchConstants.Clock)]
    public string? Clock { get; set; }

    [JsonPropertyName(LiveMatchConstants.HomeScore)]
    public int? HomeScore { get; set; }

    [JsonPropertyName(LiveMatchConstants.AwayScore)]
    public int? AwayScore { get; set; }

    /// <summary>The game's key, e.g. "SecondHalf".</summary>
    [JsonPropertyName(LiveMatchConstants.Period)]
    public string? Period { get; set; }

    [JsonPropertyName(MatchConstants.Date)]
    public string? Date { get; set; }

    [JsonPropertyName(MatchConstants.Competition)]
    public string? Competition { get; set; }

    [JsonPropertyName(MatchConstants.HomeTeamId)]
    public int? HomeTeamId { get; set; }

    [JsonPropertyName(MatchConstants.HomeTeamName)]
    public string? HomeTeamName { get; set; }

    [JsonPropertyName(MatchConstants.AwayTeamId)]
    public int? AwayTeamId { get; set; }

    [JsonPropertyName(MatchConstants.AwayTeamName)]
    public string? AwayTeamName { get; set; }
}
