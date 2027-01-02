using FootballManager.Domain.Staff;

namespace FootballManager.Application.Interfaces;

public interface IStaffInterestGameClient
{
    Task<StaffInterestState> GetAsync(CancellationToken cancellationToken);
    Task<StaffInterestState> SetAsync(StaffInterest interest, CancellationToken cancellationToken);
}
