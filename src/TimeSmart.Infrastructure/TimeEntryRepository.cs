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
    {
        // Tri fait côté client : le fournisseur SQLite d'EF Core ne sait pas traduire un
        // ORDER BY sur un DateTimeOffset en SQL (NotSupportedException).
        var entries = await _dbContext.TimeEntries.ToListAsync(cancellationToken);
        return entries.OrderByDescending(e => e.StartedAt).ToList();
    }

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
