using Asp.Versioning;
using FootballManager.Api.Extensions;
using FootballManager.Api.Requests.Staff;
using FootballManager.Api.Responses.Staff;
using FootballManager.Application.Services;
using FootballManager.Domain.Staff;
using Mapster;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace FootballManager.Api.Controllers;

[ApiController]
[ApiVersion(Versions.V1)]
[Route("api/v{version:apiVersion}/staff/search")]
public class StaffSearchController(StaffSearchService service) : ControllerBase
{
    /// <summary>Preview the current search and requested filters, or apply and return a page of matches.</summary>
    [HttpPut]
    public async Task<Results<Ok<StaffSearchResponse>, BadRequest, NotFound, ProblemHttpResult>> RunAsync(
        [FromBody] StaffSearchRequest request, [FromQuery] bool apply = false, CancellationToken cancellationToken = default)
    {
        var result = await service.RunAsync(request.Adapt<StaffSearchCriteria>(), apply, cancellationToken);
        return result.ToGetResult<StaffSearchResult, StaffSearchResponse>(page => page.Adapt<StaffSearchResponse>());
    }

    /// <summary>Read the current FM search. Minimum attributes and sorting are applied only to the returned data.</summary>
    [HttpGet]
    public async Task<Results<Ok<StaffSearchResponse>, BadRequest, NotFound, ProblemHttpResult>> ResultsAsync(
        [FromQuery] StaffSearchRequest request, CancellationToken cancellationToken)
    {
        var result = await service.ResultsAsync(request.Adapt<StaffSearchCriteria>(), cancellationToken);
        return result.ToGetResult<StaffSearchResult, StaffSearchResponse>(page => page.Adapt<StaffSearchResponse>());
    }
}
