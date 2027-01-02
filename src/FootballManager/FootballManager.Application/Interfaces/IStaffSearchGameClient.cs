using FootballManager.Domain.Staff;

namespace FootballManager.Application.Interfaces;

public interface IStaffSearchGameClient
{
    Task<StaffSearchState> ReadSearchAsync(CancellationToken cancellationToken);
    Task<StaffSearchState> ApplyAsync(StaffSearchFilters filters, CancellationToken cancellationToken);
    Task<List<StaffCandidate>> ReadPageAsync(int offset, int count, int available, CancellationToken cancellationToken);
}
