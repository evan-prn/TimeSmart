using TimeSmart.Domain;

namespace TimeSmart.Application;

public sealed class WorkDayService
{
    private readonly IWorkDayRepository _workDayRepository;
    private readonly IWeeklyScheduleRepository _scheduleRepository;
    private readonly IAppPreferencesRepository _preferencesRepository;

    public WorkDayService(
        IWorkDayRepository workDayRepository,
        IWeeklyScheduleRepository scheduleRepository,
        IAppPreferencesRepository preferencesRepository)
    {
        _workDayRepository = workDayRepository;
        _scheduleRepository = scheduleRepository;
        _preferencesRepository = preferencesRepository;
    }

    public async Task<IReadOnlyList<WorkDayCalendarEntry>> GetMonthAsync(int year, int month, CancellationToken cancellationToken = default)
    {
        var schedule = await _scheduleRepository.GetAsync(cancellationToken);
        var start = new DateOnly(year, month, 1);
        var end = start.AddMonths(1).AddDays(-1);
        var entries = await _workDayRepository.GetByDateRangeAsync(start, end, cancellationToken);
        var byDate = entries.ToDictionary(w => w.Date);

        var result = new List<WorkDayCalendarEntry>();
        for (var date = start; date <= end; date = date.AddDays(1))
        {
            byDate.TryGetValue(date, out var entry);
            var expected = schedule.GetExpectedDuration(date.DayOfWeek);
            result.Add(new WorkDayCalendarEntry(
                date,
                expected,
                entry?.StartTime,
                entry?.EndTime,
                entry?.BreakDuration,
                entry?.WorkedDuration,
                WorkDayStatusCalculator.Compute(expected, entry),
                entry?.Id,
                entry?.Note));
        }

        return result;
    }

    public async Task<WorkDayCalendarEntry> GetDayAsync(DateOnly date, CancellationToken cancellationToken = default)
    {
        var schedule = await _scheduleRepository.GetAsync(cancellationToken);
        var entry = await _workDayRepository.GetByDateAsync(date, cancellationToken);
        var expected = schedule.GetExpectedDuration(date.DayOfWeek);

        return new WorkDayCalendarEntry(
            date,
            expected,
            entry?.StartTime,
            entry?.EndTime,
            entry?.BreakDuration,
            entry?.WorkedDuration,
            WorkDayStatusCalculator.Compute(expected, entry),
            entry?.Id,
            entry?.Note);
    }

    public async Task SaveDayAsync(DateOnly date, TimeOnly startTime, TimeOnly endTime, TimeSpan breakDuration, string? note, CancellationToken cancellationToken = default)
    {
        // L'arrondi s'applique ici et non à la saisie : il change la valeur enregistrée,
        // pas seulement son affichage. Le faire dans l'interface laisserait passer toute
        // écriture venue d'ailleurs (import, ligne de commande, test).
        var preferences = await _preferencesRepository.GetAsync(cancellationToken);
        startTime = preferences.RoundEntryTime(startTime);
        endTime = preferences.RoundEntryTime(endTime);

        var existing = await _workDayRepository.GetByDateAsync(date, cancellationToken);
        if (existing is null)
        {
            await _workDayRepository.AddAsync(new WorkDay(Guid.NewGuid(), date, startTime, endTime, breakDuration, note), cancellationToken);
        }
        else
        {
            existing.Edit(startTime, endTime, breakDuration, note);
            await _workDayRepository.UpdateAsync(existing, cancellationToken);
        }
    }

    public Task DeleteDayAsync(Guid workDayId, CancellationToken cancellationToken = default)
        => _workDayRepository.DeleteAsync(workDayId, cancellationToken);
}
