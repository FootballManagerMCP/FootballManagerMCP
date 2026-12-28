using Asp.Versioning;
using FootballManager.Api.Extensions;
using FootballManager.Api.Responses.Continuing;
using FootballManager.Application.Services;
using FootballManager.Domain.Continuing;
using Mapster;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace FootballManager.Api.Controllers;

[ApiController]
[ApiVersion(Versions.V1)]
[Route("api/v{version:apiVersion}/[controller]")]
public class ContinueController(IContinueService continueService) : ControllerBase
{
    /// <summary>
    /// Takes the game one step on, as its Continue button does: opens the unread messages, or else moves on in time and
    /// opens those that arrive. Stops at a message waiting for an answer, a match or another of the game's screens.
    /// </summary>
    /// <param name="apply">False (the default) only says where the button stands; true presses it, once the user has agreed.</param>
    [HttpPost]
    public async Task<Results<Ok<ContinuedGameResponse>, BadRequest, NotFound, ProblemHttpResult>> ContinueAsync(
        [FromQuery] bool apply = false,
        CancellationToken cancellationToken = default)
    {
        var result = await continueService.ContinueAsync(apply, cancellationToken);
        return result.ToGetResult<ContinuedGame, ContinuedGameResponse>(continued => continued.Adapt<ContinuedGameResponse>());
    }
}
