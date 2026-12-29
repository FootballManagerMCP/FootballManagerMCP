using Asp.Versioning;
using FootballManager.Api.Extensions;
using FootballManager.Api.Responses.Players;
using FootballManager.Application.Services;
using FootballManager.Domain.Players;
using Mapster;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace FootballManager.Api.Controllers;

[ApiController]
[ApiVersion(Versions.V1)]
[Route("api/v{version:apiVersion}/[controller]")]
public class SquadController(ISquadService squadService) : ControllerBase
{
    /// <summary>The squad of the user's first team, or of another of their club's teams, read live from the running game.</summary>
    /// <param name="includeAttributes">Add each player's visible attributes.</param>
    /// <param name="includeHidden">Add hidden attributes and current/potential ability (masked without the In-Game Editor).</param>
    /// <param name="includeStats">Add each player's numbers this season (goals, xG, key passes, ...).</param>
    /// <param name="includeContract">Add each player's contract in full, squad status, loan and promises.</param>
    /// <param name="teamId">Another of the club's teams, by its id in clubTeams (reserves, youth); the first team when left out.</param>
    [HttpGet]
    public async Task<Results<Ok<SquadResponse>, BadRequest, NotFound, ProblemHttpResult>> GetAsync(
        [FromQuery] bool includeAttributes = false,
        [FromQuery] bool includeHidden = false,
        [FromQuery] bool includeStats = false,
        [FromQuery] bool includeContract = false,
        [FromQuery] int? teamId = null,
        CancellationToken cancellationToken = default)
    {
        var result = await squadService.GetSquadAsync(
            includeAttributes, includeHidden, includeStats, includeContract, teamId, cancellationToken);
        return result.ToGetResult<Squad, SquadResponse>(s => s.Adapt<SquadResponse>());
    }
}
