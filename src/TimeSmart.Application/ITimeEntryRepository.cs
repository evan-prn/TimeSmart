using TimeSmart.Domain;

namespace TimeSmart.Application;

public interface ITimeEntryRepository
{
    Task<TimeEntry?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TimeEntry>> GetAllAsync(CancellationToken cancellationToken = default);
    Task AddAsync(TimeEntry entry, CancellationToken cancellationToken = default);
    Task UpdateAsync(TimeEntry entry, CancellationToken cancellationToken = default);
}
