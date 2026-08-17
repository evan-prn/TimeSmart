using Microsoft.EntityFrameworkCore;
using TimeSmart.Application;
using TimeSmart.Domain;

namespace TimeSmart.Infrastructure;

public sealed class WeeklyScheduleRepository : IWeeklyScheduleRepository
{
    private readonly TimeSmartDbContext _dbContext;

    public WeeklyScheduleRepository(TimeSmartDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<WeeklySchedule> GetAsync(CancellationToken cancellationToken = default)
        => await _dbContext.WeeklySchedules.FirstOrDefaultAsync(s => s.Id == WeeklySchedule.SingletonId, cancellationToken)
           ?? throw new InvalidOperationException("Le planning hebdomadaire n'a pas été initialisé (seed manquant).");

    public async Task SaveAsync(WeeklySchedule schedule, CancellationToken cancellationToken = default)
    {
        _dbContext.WeeklySchedules.Update(schedule);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
