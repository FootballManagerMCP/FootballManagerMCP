using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Domain.Matches;
using FootballManager.Infrastructure.Constants;
using FootballManager.Infrastructure.Dtos;
using FootballManager.Infrastructure.Dtos.Matches;
using FootballManager.Infrastructure.Mappings;
using Mapster;

namespace FootballManager.Infrastructure.Clients;

// Reads the user's match while it's being played, through the MCPFM plugin, from the match screen's own record: it says
// whether the match is live and who plays, and gives the clock, the score, both sides' numbers, the user's players, the
// incidents, the staff's feedback and the tactic the match is being played with.
internal sealed class LiveMatchBridgeClient(GameBridge bridge, MatchTacticReader tacticReader) : ILiveMatchGameClient
{
    public async Task<LiveMatchTactic?> GetLiveTacticAsync(CancellationToken cancellationToken = default)
    {
        var on = await MatchOnAsync(cancellationToken);

        if (on is null)
        {
            return null;
        }

        var (fixture, teamId, isHome) = on.Value;

        return new LiveMatchTactic
        {
            Date = fixture.Date,
            TeamId = teamId,
            Opponent = isHome ? fixture.AwayTeamName : fixture.HomeTeamName,
            Clock = fixture.Clock,
            Period = fixture.Period,
            Tactic = await tacticReader.ReadAsync(cancellationToken)
        };
    }

    public async Task<MatchNumbers?> GetLiveNumbersAsync(CancellationToken cancellationToken = default)
    {
        var on = await MatchOnAsync(cancellationToken);

        if (on is null)
        {
            return null;
        }

        var (fixture, _, isHome) = on.Value;
        var ours = SideAsync(isHome, cancellationToken);
        var theirs = SideAsync(!isHome, cancellationToken);

        await Task.WhenAll(ours, theirs);

        return new MatchNumbers
        {
            GoalsFor = isHome ? fixture.HomeScore : fixture.AwayScore,
            GoalsAgainst = isHome ? fixture.AwayScore : fixture.HomeScore,
            For = (await ours).Stats.Adapt<TeamMatchStats?>(),
            Against = (await theirs).Stats.Adapt<TeamMatchStats?>()
        };
    }

    public async Task<LiveMatch?> GetLiveMatchAsync(CancellationToken cancellationToken = default)
    {
        var on = await MatchOnAsync(cancellationToken);

        if (on is null)
        {
            return null;
        }

        var (fixture, teamId, isHome) = on.Value;

        // A match whose final whistle goes between these reads has no record left to read: the game is said not to have
        // answered, and asking again finds no match being played.
        var match = MatchAsync(cancellationToken);
        var ours = SideAsync(isHome, cancellationToken);
        var theirs = SideAsync(!isHome, cancellationToken);
        var lines = PlayersAsync(isHome, cancellationToken);
        var named = NamedAsync(cancellationToken);
        var incidents = IncidentsAsync(cancellationToken);

        await Task.WhenAll(match, ours, theirs, lines, named, incidents);

        var live = await match;
        var players = LiveSquad.Players(await lines, await named, teamId);

        return new LiveMatch
        {
            Date = fixture.Date,
            Competition = fixture.Competition,
            Venue = isHome ? Venue.Home : Venue.Away,
            Opponent = (isHome ? fixture.AwayTeamName : fixture.HomeTeamName) ?? string.Empty,
            Period = live.Period,
            Clock = live.Clock,
            GoalsFor = isHome ? live.HomeScore : live.AwayScore,
            GoalsAgainst = isHome ? live.AwayScore : live.HomeScore,
            TeamStats = (await ours).Stats.Adapt<TeamMatchStats?>(),
            OpponentStats = (await theirs).Stats.Adapt<TeamMatchStats?>(),
            Goals = LiveIncidents.Goals(await incidents, isHome),
            PenaltyShootout = LiveIncidents.Shootout(await incidents, isHome),
            Bookings = LiveIncidents.Bookings(await incidents, isHome),
            Players = players,
            Bench = LiveSquad.Bench(players, await named, teamId),
            Momentum = string.IsNullOrWhiteSpace(live.Momentum?.PerformanceSummary) ? null : live.Momentum.PerformanceSummary,
            Feedback = (live.Feedback ?? []).Where(feedback => !string.IsNullOrWhiteSpace(feedback.Text)).ToList().Adapt<List<MatchFeedback>>()
        };
    }

    // The user's match being played, from the match screen's record: none when the screen isn't up (the plugin has no
    // such root then), or when the match is between two other teams. The game's own "live" flags can't be trusted, the
    // match's or the next fixture's: each has stayed false through a whole match while the other was true.
    public async Task<(BridgeLiveFixtureDto Fixture, int TeamId, bool IsHome)?> MatchOnAsync(CancellationToken cancellationToken)
    {
        BridgeLiveFixtureDto match;

        try
        {
            match = (await bridge.GetRecordAsync<BridgeLiveFixtureDto>(
                BridgeQuery.FromLiveMatch().WithHumanAndTeam().Props(LiveMatchConstants.MatchOnProperties),
                cancellationToken,
                rejectionThrows: true)).Values;
        }
        catch (GameRejectedException)
        {
            return null;
        }

        var human = await bridge.GetRecordAsync<BridgeHumanDto>(
            BridgeQuery.FromHuman().Props([GameConstants.TeamName, GameConstants.TeamId]), cancellationToken);

        if (human.Values.TeamId is not { } teamId || (match.HomeTeamId != teamId && match.AwayTeamId != teamId))
        {
            return null;
        }

        return (match, teamId, match.HomeTeamId == teamId);
    }

    // A busy game can leave a read pending; it's read once more.
    private async Task<BridgeLiveMatchDto> MatchAsync(CancellationToken cancellationToken)
    {
        var query = BridgeQuery.FromLiveMatch().WithHumanAndTeam().Props(LiveMatchConstants.MatchProperties);
        var match = await bridge.GetRecordAsync<BridgeLiveMatchDto>(query, cancellationToken);

        if (match.Pending is { Count: > 0 })
        {
            match = await bridge.GetRecordAsync<BridgeLiveMatchDto>(query, cancellationToken);
        }

        return match.Values;
    }

    /// <summary>A side's players sent off so far; null when the game doesn't say.</summary>
    public async Task<int?> RedCardsAsync(bool isHome, CancellationToken cancellationToken)
    {
        return (await SideAsync(isHome, cancellationToken)).Stats?.RedCards;
    }

    /// <summary>The user's players hurt in the match so far; null when the game doesn't say.</summary>
    public async Task<int?> InjuredPlayersAsync(int? teamId, CancellationToken cancellationToken)
    {
        var named = await bridge.GetListAsync<BridgeMatchPlayerDto>(
            BridgeQuery.FromLiveMatch()
                .List(LiveMatchConstants.MatchPlayers)
                .WithHumanAndTeam()
                .Props(LiveMatchConstants.MatchPlayerInjuryProperties),
            cancellationToken);

        return LiveSquad.Injured(named.Items.Select(item => item.Values), teamId);
    }

    // One side's numbers, as a played match's are read (context isHomeTeam).
    private async Task<BridgeMatchSideDto> SideAsync(bool isHome, CancellationToken cancellationToken)
    {
        var query = BridgeQuery.FromLiveMatch()
            .WithHumanAndTeam()
            .Context(MatchConstants.IsHomeTeam, isHome)
            .Props([MatchConstants.TeamStats]);
        var side = await bridge.GetRecordAsync<BridgeMatchSideDto>(query, cancellationToken);

        if (side.Pending is { Count: > 0 })
        {
            side = await bridge.GetRecordAsync<BridgeMatchSideDto>(query, cancellationToken);
        }

        return side.Values;
    }

    // The user's players who have played, in lineup order.
    private async Task<List<BridgePlayerMatchStatsDto>> PlayersAsync(bool isHome, CancellationToken cancellationToken)
    {
        var players = await bridge.GetListAsync<BridgePlayerMatchStatsDto>(
            BridgeQuery.FromLiveMatch()
                .List(MatchConstants.PlayerStats)
                .WithHumanAndTeam()
                .Context(MatchConstants.IsHomeTeam, isHome)
                .Props(LiveMatchConstants.PlayerProperties),
            cancellationToken);

        return players.Items.Select(item => item.Values).ToList();
    }

    // Both sides' players named for the match, with their condition as it goes.
    public async Task<List<BridgeMatchPlayerDto>> NamedAsync(CancellationToken cancellationToken)
    {
        var named = await bridge.GetListAsync<BridgeMatchPlayerDto>(
            BridgeQuery.FromLiveMatch()
                .List(LiveMatchConstants.MatchPlayers)
                .WithHumanAndTeam()
                .Props(LiveMatchConstants.MatchPlayerProperties),
            cancellationToken);

        return named.Items.Select(item => item.Values).ToList();
    }

    // A goal no one set up leaves its assister's name unanswered, as does a booking.
    private async Task<List<BridgeLiveIncidentDto>> IncidentsAsync(CancellationToken cancellationToken)
    {
        var incidents = await bridge.GetListAsync<BridgeLiveIncidentDto>(
            BridgeQuery.FromLiveMatch()
                .List(MatchConstants.Incidents)
                .WithHumanAndTeam()
                .Context(MatchConstants.ShowAllEventTypes, true)
                .Props(LiveMatchConstants.IncidentProperties),
            cancellationToken,
            gapsExpected: true);

        return incidents.Items.Select(item => item.Values).ToList();
    }
}
