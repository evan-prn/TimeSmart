using TimeSmart.Domain;

namespace TimeSmart.Application;

public interface IWeeklyScheduleRepository
{
    Task<WeeklySchedule> GetAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(WeeklySchedule schedule, CancellationToken cancellationToken = default);
}
