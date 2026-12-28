using System.Globalization;
using System.Text.RegularExpressions;
using FootballManager.Domain.Matches;
using FootballManager.Domain.Teams;
using FootballManager.Infrastructure.Constants;
using FootballManager.Infrastructure.Dtos.Matches;
using FootballManager.Infrastructure.Dtos.Scouting;
using FootballManager.Infrastructure.Dtos.Teams;

namespace FootballManager.Infrastructure.Mappings;

// The opposition report's points and bans as the domain's.
internal static partial class OppositionReportMapping
{
    public static List<ReportNote> Notes(List<BridgeProConDto>? points)
    {
        return (points ?? [])
            .Select(point => new ReportNote { Topic = Clean(point.ProConsShortString), Detail = Clean(point.ProConsLongString) })
            .Where(note => note.Detail.Length > 0)
            .ToList();
    }

    public static BannedPlayer Ban(BridgeBanDto ban, BridgeReportPlayerDto? player, BanMatch? nextAvailable = null)
    {
        return new BannedPlayer
        {
            PlayerId = player?.Id,
            Name = player?.Name,
            Reason = ban.ActiveBanReason,
            MatchesRemaining = ban.ActiveBanMatchesRemaining,
            Scope = ban.BanScope?.BanScopeString,
            NextAvailable = nextAvailable
        };
    }

    public static BookingRisk Risk(BridgePotentialBanDto ban, BridgeReportPlayerDto? player, BanMatch? nextMatchAtRisk)
    {
        return new BookingRisk
        {
            PlayerId = player?.Id,
            Name = player?.Name,
            Scope = ban.BanScope?.BanScopeString,
            YellowCards = ban.PotentialBanYellowsAccumulated,
            BanThreshold = ban.PotentialBanYellowsMax,
            Description = ban.Description,
            NextMatchAtRisk = nextMatchAtRisk
        };
    }

    // Seen from the player's team; a fixture without a date yet has nothing to show.
    public static BanMatch? Match(BridgeFixtureDto? fixture, int teamId)
    {
        if (fixture is not { HasDate: true })
        {
            return null;
        }

        var isHome = fixture.HomeTeamId == teamId;

        return new BanMatch
        {
            Date = DateOnly.ParseExact(fixture.Date!, MatchConstants.DateFormat, CultureInfo.InvariantCulture),
            Competition = fixture.Competition,
            OpponentId = isHome ? fixture.AwayTeamId : fixture.HomeTeamId,
            Opponent = isHome ? fixture.AwayTeamName : fixture.HomeTeamName,
            Venue = isHome ? Venue.Home : Venue.Away
        };
    }

    public static InjuredPlayer Injured(BridgeInjuredPlayerDto player)
    {
        return new InjuredPlayer
        {
            PlayerId = player.Id,
            Name = player.Name,
            Positions = player.Positions,
            Injury = player.Injury,
            Return = player.Return,
            ReturnDays = player.ReturnDays
        };
    }

    // The game leaves a double space where it drops a word.
    private static string Clean(string? text)
    {
        return Spaces().Replace(text ?? string.Empty, " ").Trim();
    }

    [GeneratedRegex(@"\s{2,}")]
    private static partial Regex Spaces();
}
