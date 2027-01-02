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
[Route("api/v{version:apiVersion}/staff/interest")]
public class StaffInterestController(StaffInterestService service) : ControllerBase
{
    [HttpGet]
    public Task<Results<Ok<StaffInterestResponse>, BadRequest, NotFound, ProblemHttpResult>> GetAsync(
        CancellationToken cancellationToken) => RunAsync(null, false, cancellationToken);

    [HttpPut]
    public Task<Results<Ok<StaffInterestResponse>, BadRequest, NotFound, ProblemHttpResult>> SetAsync(
        [FromBody] StaffInterestRequest request, [FromQuery] bool apply = false, CancellationToken cancellationToken = default) =>
        RunAsync(request, apply, cancellationToken);

    private async Task<Results<Ok<StaffInterestResponse>, BadRequest, NotFound, ProblemHttpResult>> RunAsync(
        StaffInterestRequest? request, bool apply, CancellationToken cancellationToken)
    {
        var result = await service.RunAsync(request?.Adapt<StaffInterest>(), apply, cancellationToken);
        return result.ToGetResult<StaffInterestState, StaffInterestResponse>(state =>
        {
            var response = state.Interest.Adapt<StaffInterestResponse>();
            response.PeopleFound = state.PeopleFound;
            response.Planned = request;
            response.Applied = request is null ? null : apply;
            return response;
        });
    }
}
