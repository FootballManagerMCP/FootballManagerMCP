using FluentResults;
using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Application.ResultErrors;
using FootballManager.Domain.Staff;

namespace FootballManager.Application.Services;

public class StaffInterestService(IStaffInterestGameClient client)
{
    public async Task<Result<StaffInterestState>> RunAsync(StaffInterest? interest, bool apply, CancellationToken cancellationToken)
    {
        try
        {
            return !apply || interest is null
                ? await client.GetAsync(cancellationToken)
                : await client.SetAsync(interest, cancellationToken);
        }
        catch (GameRejectedException exception)
        {
            return Result.Fail<StaffInterestState>(new ValidationError(nameof(interest), [exception.Message]));
        }
        catch (GameUnavailableException exception)
        {
            return Result.Fail<StaffInterestState>(new GameUnavailableError(exception.Message));
        }
    }
}
