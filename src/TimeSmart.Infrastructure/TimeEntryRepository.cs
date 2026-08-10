using Microsoft.EntityFrameworkCore;
using TimeSmart.Application;
using TimeSmart.Domain;

namespace TimeSmart.Infrastructure;

public sealed class TimeEntryRepository : ITimeEntryRepository
{
    private readonly TimeSmartDbContext _dbContext;

    public TimeEntryRepository(TimeSmartDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<TimeEntry?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => _dbContext.TimeEntries.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public async Task<IReadOnlyList<TimeEntry>> GetAllAsync(CancellationToken cancellationToken = default)
        => await _dbContext.TimeEntries.OrderByDescending(e => e.StartedAt).ToListAsync(cancellationToken);

    public async Task AddAsync(TimeEntry entry, CancellationToken cancellationToken = default)
    {
        await _dbContext.TimeEntries.AddAsync(entry, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(TimeEntry entry, CancellationToken cancellationToken = default)
    {
        _dbContext.TimeEntries.Update(entry);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
