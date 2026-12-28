using FootballManager.Domain.Matches;
using FootballManager.Domain.Teams;
using FootballManager.Infrastructure.Dtos.Matches;
using FootballManager.Infrastructure.Dtos.Scouting;
using FootballManager.Infrastructure.Dtos.Teams;
using FootballManager.Infrastructure.Mappings;

namespace FootballManager.Tests;

public class OppositionReportMappingTests
{
    [Fact]
    public void A_report_point_keeps_topic_and_sentence()
    {
        var notes = OppositionReportMapping.Notes(
        [
            new BridgeProConDto { ProConsShortString = "Corners", ProConsLongString = "The squad tend to lack good corner-taking." }
        ]);

        Assert.Equal("Corners", notes[0].Topic);
        Assert.Equal("The squad tend to lack good corner-taking.", notes[0].Detail);
    }

    [Fact]
    public void Report_sentences_lose_doubled_spaces_and_blank_points_are_dropped()
    {
        var notes = OppositionReportMapping.Notes(
        [
            new BridgeProConDto { ProConsShortString = "Defence", ProConsLongString = "Daniel Muñoz  is a very good option." },
            new BridgeProConDto { ProConsShortString = "Empty", ProConsLongString = " " }
        ]);

        Assert.Equal("Daniel Muñoz is a very good option.", Assert.Single(notes).Detail);
    }

    [Fact]
    public void A_ban_keeps_reason_matches_left_and_scope()
    {
        var ban = OppositionReportMapping.Ban(
            new BridgeBanDto
            {
                ActiveBanReason = "Sending off",
                ActiveBanMatchesRemaining = 1,
                BanScope = new BridgeBanScopeDto { BanScopeString = "English" }
            },
            new BridgeReportPlayerDto { Id = 18110473, Name = "Maxim De Cuyper" });

        Assert.Equal("Maxim De Cuyper", ban.Name);
        Assert.Equal("Sending off", ban.Reason);
        Assert.Equal(1, ban.MatchesRemaining);
        Assert.Equal("English", ban.Scope);
        Assert.Null(ban.NextAvailable);
    }

    [Theory]
    [InlineData(630, 667, "Ipswich", Venue.Away)]
    [InlineData(667, 630, "Chelsea", Venue.Home)]
    public void A_ban_match_is_seen_from_the_players_team(int teamId, int opponentId, string opponent, Venue venue)
    {
        var match = OppositionReportMapping.Match(IpswichChelsea("2026-12-30"), teamId);

        Assert.NotNull(match);
        Assert.Equal(new DateOnly(2026, 12, 30), match.Date);
        Assert.Equal("Premier League", match.Competition);
        Assert.Equal(opponentId, match.OpponentId);
        Assert.Equal(opponent, match.Opponent);
        Assert.Equal(venue, match.Venue);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void A_ban_match_without_a_date_is_left_out(string? date)
    {
        Assert.Null(OppositionReportMapping.Match(IpswichChelsea(date), 630));
        Assert.Null(OppositionReportMapping.Match(null, 630));
    }

    [Fact]
    public void A_booking_risk_keeps_cards_threshold_scope_and_match()
    {
        var match = new BanMatch { Opponent = "Coventry" };

        var risk = OppositionReportMapping.Risk(
            new BridgePotentialBanDto
            {
                PotentialBanYellowsAccumulated = 4,
                PotentialBanYellowsMax = 5,
                Description = "1 booking from ban (1 match)",
                BanScope = new BridgeBanScopeDto { BanScopeString = "English" }
            },
            new BridgeReportPlayerDto { Id = 28108035, Name = "Reece James" },
            match);

        Assert.Equal(28108035, risk.PlayerId);
        Assert.Equal("Reece James", risk.Name);
        Assert.Equal(4, risk.YellowCards);
        Assert.Equal(5, risk.BanThreshold);
        Assert.Equal("English", risk.Scope);
        Assert.Equal("1 booking from ban (1 match)", risk.Description);
        Assert.Same(match, risk.NextMatchAtRisk);
    }

    private static BridgeFixtureDto IpswichChelsea(string? date)
    {
        return new BridgeFixtureDto
        {
            Date = date,
            Competition = "Premier League",
            HomeTeamId = 667,
            HomeTeamName = "Ipswich",
            AwayTeamId = 630,
            AwayTeamName = "Chelsea"
        };
    }
}
