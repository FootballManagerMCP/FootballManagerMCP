using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Domain.Matches.Playing;
using FootballManager.Infrastructure.Constants;
using FootballManager.Infrastructure.Dtos.Continuing;
using FootballManager.Infrastructure.Dtos.Matches;

namespace FootballManager.Infrastructure.Clients;

// Takes the user through their match with the plugin: the yes to the team, and the match screen's play button.
internal sealed class MatchPlayBridgeClient(GameBridge bridge, LiveMatchBridgeClient liveMatch) : IMatchPlayGameClient
{
    public async Task<MatchStanding> GetStandingAsync(CancellationToken cancellationToken = default)
    {
        var button = bridge.GetRecordAsync<BridgeContinueDto>(
            BridgeQuery.FromContinueButton().Props([ContinueConstants.State]), cancellationToken);
        var match = liveMatch.MatchOnAsync(cancellationToken);

        await Task.WhenAll(button, match);

        var state = (await button).Values.State;

        if (await match is not { } on)
        {
            return new MatchStanding { Stage = MatchPlayConstants.StageOffScreen(state), Key = state };
        }

        var (fixture, teamId, isHome) = on;
        var playing = PlayingAsync(cancellationToken);
        var injured = liveMatch.InjuredPlayersAsync(teamId, cancellationToken);
        var redCards = Task.WhenAll(liveMatch.RedCardsAsync(isHome: true, cancellationToken), liveMatch.RedCardsAsync(isHome: false, cancellationToken));

        await Task.WhenAll(playing, redCards, injured);

        return new MatchStanding
        {
            Stage = MatchPlayConstants.StageOnScreen(state, fixture.Period, (await playing).IsPlaying),
            Key = state,
            IsOnScreen = true,
            Opponent = isHome ? fixture.AwayTeamName : fixture.HomeTeamName,
            Clock = fixture.Clock,
            Period = fixture.Period,
            GoalsFor = isHome ? fixture.HomeScore : fixture.AwayScore,
            GoalsAgainst = isHome ? fixture.AwayScore : fixture.HomeScore,
            RedCards = (await redCards).Aggregate((int?)0, (sum, side) => sum + side),
            InjuredPlayers = await injured,
            IsHeldForInjury = (await playing).IsTacticsScreenForced == true
        };
    }

    public Task ConfirmTeamAsync(CancellationToken cancellationToken = default)
    {
        var write = BridgeQuery.OnActiveTactic(forWrite: true)
            .ToWrite(MatchPlayConstants.EventEndpoint, ("type", MatchPlayConstants.SubmitEvent), ("template", "none"));

        return bridge.WriteAsync<object>(write, cancellationToken);
    }

    public async Task<bool> SetPlayingAsync(bool playing, CancellationToken cancellationToken = default)
    {
        var write = BridgeQuery.Write(MatchPlayConstants.PlaybackEndpoint, [("playing", playing ? "true" : "false")]);
        var playback = await bridge.WriteAsync<BridgeMatchPlaybackDto>(write, cancellationToken);

        return playback.Playing ?? throw new GameUnavailableException("The game didn't say whether the match is being played.");
    }

    public Task CloseTacticsScreenAsync(CancellationToken cancellationToken = default)
    {
        return bridge.WriteAsync<object>(BridgeQuery.Write(MatchPlayConstants.TacticsScreenEndpoint, []), cancellationToken);
    }

    private async Task<BridgeMatchPlayingDto> PlayingAsync(CancellationToken cancellationToken)
    {
        var match = await bridge.GetRecordAsync<BridgeMatchPlayingDto>(
            BridgeQuery.FromLiveMatch()
                .WithHumanAndTeam()
                .Props([MatchPlayConstants.IsPlaying, MatchPlayConstants.TacticsForcedOpen]),
            cancellationToken);

        return match.Values;
    }
}
