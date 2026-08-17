using Microsoft.EntityFrameworkCore;
using TimeSmart.Application;
using TimeSmart.Domain;

namespace TimeSmart.Infrastructure;

public sealed class WorkDayRepository : IWorkDayRepository
{
    private readonly TimeSmartDbContext _dbContext;

    public WorkDayRepository(TimeSmartDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<WorkDay?> GetByDateAsync(DateOnly date, CancellationToken cancellationToken = default)
        => _dbContext.WorkDays.FirstOrDefaultAsync(w => w.Date == date, cancellationToken);

    public async Task<IReadOnlyList<WorkDay>> GetByDateRangeAsync(DateOnly start, DateOnly end, CancellationToken cancellationToken = default)
        => await _dbContext.WorkDays
            .Where(w => w.Date >= start && w.Date <= end)
            .OrderBy(w => w.Date)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<WorkDay>> GetAllAsync(CancellationToken cancellationToken = default)
        => await _dbContext.WorkDays.OrderBy(w => w.Date).ToListAsync(cancellationToken);

    public async Task AddAsync(WorkDay workDay, CancellationToken cancellationToken = default)
    {
        await _dbContext.WorkDays.AddAsync(workDay, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(WorkDay workDay, CancellationToken cancellationToken = default)
    {
        _dbContext.WorkDays.Update(workDay);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.WorkDays.FirstOrDefaultAsync(w => w.Id == id, cancellationToken);
        if (entity is null)
            return;

        _dbContext.WorkDays.Remove(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    // ExecuteDeleteAsync émet un DELETE unique au lieu de charger toutes les entités
    // pour les marquer une à une : sur plusieurs années de saisies, la différence
    // n'est pas anecdotique.
    public Task<int> DeleteAllAsync(CancellationToken cancellationToken = default)
        => _dbContext.WorkDays.ExecuteDeleteAsync(cancellationToken);
}
