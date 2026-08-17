using TimeSmart.Domain;

namespace TimeSmart.Application;

public sealed class WorkScheduleService
{
    private readonly IWeeklyScheduleRepository _repository;

    public WorkScheduleService(IWeeklyScheduleRepository repository)
    {
        _repository = repository;
    }

    public Task<WeeklySchedule> GetAsync(CancellationToken cancellationToken = default)
        => _repository.GetAsync(cancellationToken);

    public async Task UpdateAsync(
        TimeSpan monday, TimeSpan tuesday, TimeSpan wednesday, TimeSpan thursday,
        TimeSpan friday, TimeSpan saturday, TimeSpan sunday,
        CancellationToken cancellationToken = default)
    {
        var schedule = await _repository.GetAsync(cancellationToken);
        schedule.Update(monday, tuesday, wednesday, thursday, friday, saturday, sunday);
        await _repository.SaveAsync(schedule, cancellationToken);
    }
}
