using Asp.Versioning;
using FootballManager.Api.Extensions;
using FootballManager.Api.Requests.Matches;
using FootballManager.Api.Responses.Matches;
using FootballManager.Application.Services;
using FootballManager.Domain.Matches;
using FootballManager.Domain.Matches.Editing;
using FootballManager.Domain.Matches.Playing;
using Mapster;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace FootballManager.Api.Controllers;

[ApiController]
[ApiVersion(Versions.V1)]
[Route("api/v{version:apiVersion}/[controller]")]
public class MatchesController(
    IMatchesService matchesService, IMatchEditingService matchEditingService, IMatchPlayService matchPlayService) : ControllerBase
{
    /// <summary>
    /// The user's season so far, read live from the running game: the record over competitive matches (overall, home
    /// and away), every match played and the next few.
    /// </summary>
    /// <param name="includeFriendlies">List friendlies among the matches played (they never count in the record).</param>
    [HttpGet]
    public async Task<Results<Ok<SeasonMatchesResponse>, BadRequest, NotFound, ProblemHttpResult>> GetAsync(
        [FromQuery] bool includeFriendlies = false,
        CancellationToken cancellationToken = default)
    {
        var result = await matchesService.GetMatchesAsync(includeFriendlies, cancellationToken);
        return result.ToGetResult<SeasonMatches, SeasonMatchesResponse>(m => m.Adapt<SeasonMatchesResponse>());
    }

    /// <summary>
    /// The user's match being played, as it stands: the clock, the score, both teams' numbers, the goals and bookings, the
    /// user's players and the staff's touchline feedback. 404 when no match is being played.
    /// </summary>
    [HttpGet("live")]
    public async Task<Results<Ok<LiveMatchResponse>, BadRequest, NotFound, ProblemHttpResult>> GetLiveAsync(
        CancellationToken cancellationToken = default)
    {
        var result = await matchesService.GetLiveMatchAsync(cancellationToken);
        return result.ToGetResult<LiveMatch, LiveMatchResponse>(m => m.Adapt<LiveMatchResponse>());
    }

    /// <summary>
    /// Changes the user's match being played: its mentality, team instructions and substitutions. Checks the changes and
    /// plans them, and with <paramref name="apply"/> writes them. 404 when no match is being played.
    /// </summary>
    /// <param name="request">What to change, by key and player id; anything left out stays as it is.</param>
    /// <param name="apply">False (the default) changes nothing in the game; true writes, once the user has agreed.</param>
    [HttpPost("live/changes")]
    public async Task<Results<Ok<MatchEditResponse>, BadRequest, NotFound, ProblemHttpResult>> ChangeLiveAsync(
        [FromBody] ChangeMatchRequest request,
        [FromQuery] bool apply = false,
        CancellationToken cancellationToken = default)
    {
        var result = await matchEditingService.ChangeMatchAsync(request.Adapt<MatchChanges>(), apply, cancellationToken);
        return result.ToGetResult<MatchEdit, MatchEditResponse>(e => e.Adapt<MatchEditResponse>());
    }

    /// <summary>
    /// Plays the user's match up to its next check and pauses it there: confirms the team and kicks off when it hasn't
    /// started, stops at a goal, a red card, an interruption or the end of a period, and leaves the match once it's over.
    /// 404 when there's no match to play.
    /// </summary>
    /// <param name="untilMinute">The match minute to stop at; left out, the next quarter of an hour.</param>
    /// <param name="apply">False (the default) only says where the match stands; true plays it, once the user has agreed.</param>
    [HttpPost("live/play")]
    public async Task<Results<Ok<PlayedMatchResponse>, BadRequest, NotFound, ProblemHttpResult>> PlayLiveAsync(
        [FromQuery] int? untilMinute = null,
        [FromQuery] bool apply = false,
        CancellationToken cancellationToken = default)
    {
        var result = await matchPlayService.PlayAsync(untilMinute, apply, cancellationToken);
        return result.ToGetResult<PlayedMatch, PlayedMatchResponse>(p => p.Adapt<PlayedMatchResponse>());
    }

    /// <summary>One match in depth: both teams' numbers, the goals, and the user's players with positions, roles and stats.</summary>
    /// <param name="date">The match date, yyyy-MM-dd.</param>
    [HttpGet("{date}")]
    public async Task<Results<Ok<MatchDetailResponse>, BadRequest, NotFound, ProblemHttpResult>> GetMatchAsync(
        string date,
        CancellationToken cancellationToken = default)
    {
        var result = await matchesService.GetMatchAsync(date, cancellationToken);
        return result.ToGetResult<MatchDetail, MatchDetailResponse>(m => m.Adapt<MatchDetailResponse>());
    }

    /// <summary>
    /// A match's Data Hub charts: both teams' action zones, average positions and pass maps or, with a player, his heat
    /// map. 404 when there's no such match, or no heat map for the player.
    /// </summary>
    /// <param name="date">The match date, yyyy-MM-dd.</param>
    /// <param name="playerId">A player of either team, to get his heat map instead of the teams' charts.</param>
    [HttpGet("{date}/charts")]
    public async Task<Results<Ok<MatchChartsResponse>, BadRequest, NotFound, ProblemHttpResult>> GetMatchChartsAsync(
        string date,
        [FromQuery] int? playerId = null,
        CancellationToken cancellationToken = default)
    {
        var result = await matchesService.GetMatchChartsAsync(date, playerId, cancellationToken);
        return result.ToGetResult<MatchCharts, MatchChartsResponse>(m => m.Adapt<MatchChartsResponse>());
    }
}
