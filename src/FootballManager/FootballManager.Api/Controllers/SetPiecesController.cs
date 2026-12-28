using Asp.Versioning;
using FootballManager.Api.Extensions;
using FootballManager.Api.Requests.SetPieces;
using FootballManager.Api.Responses.SetPieces;
using FootballManager.Application.Services;
using FootballManager.Domain.SetPieces;
using Mapster;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace FootballManager.Api.Controllers;

[ApiController]
[ApiVersion(Versions.V1)]
[Route("api/v{version:apiVersion}/[controller]")]
public class SetPiecesController(ISetPiecesService setPiecesService) : ControllerBase
{
    /// <summary>The team's set piece routines, attacking and defending, with their takers and every player's job.</summary>
    [HttpGet]
    public async Task<Results<Ok<TeamSetPiecesResponse>, BadRequest, NotFound, ProblemHttpResult>> GetAsync(
        CancellationToken cancellationToken = default)
    {
        var result = await setPiecesService.GetSetPiecesAsync(cancellationToken);
        return result.ToGetResult<TeamSetPieces, TeamSetPiecesResponse>(s => s.Adapt<TeamSetPiecesResponse>());
    }

    /// <summary>Draws up every routine again from the answers to the game's set piece wizard.</summary>
    /// <param name="request">The answers, by key; a question left out gets the staff's recommendation.</param>
    /// <param name="apply">False (the default) only checks the answers; true replaces the routines, once the user has agreed.</param>
    [HttpPost]
    public async Task<Results<Ok<SetPiecesEditResponse>, BadRequest, NotFound, ProblemHttpResult>> SetAsync(
        [FromBody] SetSetPiecesRequest request,
        [FromQuery] bool apply = false,
        CancellationToken cancellationToken = default)
    {
        var result = await setPiecesService.SetSetPiecesAsync(request.Adapt<SetPieceChoices>(), apply, cancellationToken);
        return result.ToGetResult<SetPiecesEdit, SetPiecesEditResponse>(e => e.Adapt<SetPiecesEditResponse>());
    }
}
