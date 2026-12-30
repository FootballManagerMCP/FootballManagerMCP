using Asp.Versioning;
using FootballManager.Api.Extensions;
using FootballManager.Api.Requests.Tactics.Opposition;
using FootballManager.Api.Responses.Tactics.Opposition;
using FootballManager.Application.Services;
using FootballManager.Domain.Tactics.Opposition;
using Mapster;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace FootballManager.Api.Controllers;

[ApiController]
[ApiVersion(Versions.V1)]
[Route("api/v{version:apiVersion}/[controller]")]
public class OppositionInstructionsController(IOppositionInstructionsService service) : ControllerBase
{
    /// <summary>The instructions for the next opponent: per player of the expected eleven, and per position.</summary>
    [HttpGet]
    public async Task<Results<Ok<OppositionInstructionsResponse>, BadRequest, NotFound, ProblemHttpResult>> GetAsync(
        CancellationToken cancellationToken = default)
    {
        var result = await service.GetAsync(cancellationToken);
        return result.ToGetResult<OppositionInstructions, OppositionInstructionsResponse>(i => i.Adapt<OppositionInstructionsResponse>());
    }

    /// <summary>Sets instructions for single opponents; those per position and the other players' stay as they are.</summary>
    /// <param name="request">The players and their instructions, by key.</param>
    /// <param name="apply">False (the default) changes nothing in the game; true writes, once the user has agreed.</param>
    [HttpPost]
    public async Task<Results<Ok<OppositionInstructionsEditResponse>, BadRequest, NotFound, ProblemHttpResult>> SetAsync(
        [FromBody] SetOppositionInstructionsRequest request,
        [FromQuery] bool apply = false,
        CancellationToken cancellationToken = default)
    {
        var changes = (request.Players ?? []).Adapt<List<OppositionPlayerChange>>();
        var result = await service.SetAsync(changes, apply, cancellationToken);
        return result.ToGetResult<OppositionInstructionsEdit, OppositionInstructionsEditResponse>(e => e.Adapt<OppositionInstructionsEditResponse>());
    }
}
