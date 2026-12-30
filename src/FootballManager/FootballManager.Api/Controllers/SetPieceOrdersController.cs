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
public class SetPieceOrdersController(ISetPieceOrdersService service) : ControllerBase
{
    /// <summary>The order of the takers and of the groups of jobs for an attacking set piece, and of the penalty takers.</summary>
    [HttpGet("{setPiece}")]
    public async Task<Results<Ok<SetPieceOrdersResponse>, BadRequest, NotFound, ProblemHttpResult>> GetAsync(
        SetPieceType setPiece, CancellationToken cancellationToken = default)
    {
        var result = await service.GetAsync(setPiece, cancellationToken);
        return result.ToGetResult<SetPieceOrders, SetPieceOrdersResponse>(o => o.Adapt<SetPieceOrdersResponse>());
    }

    /// <summary>Changes the orders asked for, and leaves the others alone.</summary>
    /// <param name="setPiece">The attacking set piece.</param>
    /// <param name="request">Who or what comes first in each order, by id.</param>
    /// <param name="apply">False (the default) changes nothing in the game; true writes, once the user has agreed.</param>
    [HttpPost("{setPiece}")]
    public async Task<Results<Ok<SetPieceOrdersEditResponse>, BadRequest, NotFound, ProblemHttpResult>> SetAsync(
        SetPieceType setPiece,
        [FromBody] SetSetPieceOrdersRequest request,
        [FromQuery] bool apply = false,
        CancellationToken cancellationToken = default)
    {
        var result = await service.SetAsync(setPiece, request.Adapt<SetPieceOrderChanges>(), apply, cancellationToken);
        return result.ToGetResult<SetPieceOrdersEdit, SetPieceOrdersEditResponse>(e => e.Adapt<SetPieceOrdersEditResponse>());
    }
}
