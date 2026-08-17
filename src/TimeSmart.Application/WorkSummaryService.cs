using System.Globalization;
using TimeSmart.Domain;

namespace TimeSmart.Application;

public sealed class WorkSummaryService
{
    private readonly IWorkDayRepository _workDayRepository;
    private readonly IWeeklyScheduleRepository _scheduleRepository;

    public WorkSummaryService(IWorkDayRepository workDayRepository, IWeeklyScheduleRepository scheduleRepository)
    {
        _workDayRepository = workDayRepository;
        _scheduleRepository = scheduleRepository;
    }

    public async Task<WorkSummary> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var schedule = await _scheduleRepository.GetAsync(cancellationToken);
        var days = await _workDayRepository.GetAllAsync(cancellationToken);

        var worked = TimeSpan.Zero;
        var overtime = TimeSpan.Zero;
        var owed = TimeSpan.Zero;

        foreach (var day in days)
        {
            var expected = schedule.GetExpectedDuration(day.Date.DayOfWeek);
            var dayWorked = day.WorkedDuration;
            worked += dayWorked;

            if (dayWorked > expected)
                overtime += dayWorked - expected;
            else if (dayWorked < expected)
                owed += expected - dayWorked;
        }

        return new WorkSummary(worked, overtime, owed, overtime - owed);
    }

    public async Task<WeeklyBreakdown> GetWeeklyBreakdownAsync(DateOnly anyDateInWeek, CancellationToken cancellationToken = default)
    {
        var schedule = await _scheduleRepository.GetAsync(cancellationToken);
        var weekStart = GetMondayOfWeek(anyDateInWeek);
        var weekEnd = weekStart.AddDays(6);

        var days = await _workDayRepository.GetByDateRangeAsync(weekStart, weekEnd, cancellationToken);
        var byDate = days.ToDictionary(d => d.Date);

        var totals = ComputeWeekTotals(byDate, schedule, weekStart);
        var weekStartDateTime = weekStart.ToDateTime(TimeOnly.MinValue);

        return new WeeklyBreakdown(
            weekStart,
            weekEnd,
            ISOWeek.GetYear(weekStartDateTime),
            ISOWeek.GetWeekOfYear(weekStartDateTime),
            totals.Worked,
            totals.Expected,
            totals.Overtime,
            totals.Owed);
    }

    public async Task<DashboardStats> GetDashboardStatsAsync(CancellationToken cancellationToken = default)
    {
        var summary = await GetSummaryAsync(cancellationToken);
        var schedule = await _scheduleRepository.GetAsync(cancellationToken);
        var days = await _workDayRepository.GetAllAsync(cancellationToken);

        DateOnly? firstEntryDate = days.Count > 0 ? days.Min(d => d.Date) : null;
        var incompleteDaysCount = days.Count(day =>
            WorkDayStatusCalculator.Compute(schedule.GetExpectedDuration(day.Date.DayOfWeek), day) == WorkDayStatus.Deficit);

        var today = DateOnly.FromDateTime(DateTime.Today);
        var thisWeek = await GetWeeklyBreakdownAsync(today, cancellationToken);
        var lastWeek = await GetWeeklyBreakdownAsync(today.AddDays(-7), cancellationToken);

        return new DashboardStats(
            summary.TotalWorked,
            firstEntryDate,
            days.Count,
            summary.TotalOvertime,
            thisWeek.Overtime - lastWeek.Overtime,
            summary.TotalOwed,
            incompleteDaysCount,
            summary.Balance,
            summary.Balance >= TimeSpan.Zero);
    }

    public async Task<IReadOnlyList<WeekBalancePoint>> GetWeeklyEvolutionAsync(int weekCount = 8, CancellationToken cancellationToken = default)
    {
        var schedule = await _scheduleRepository.GetAsync(cancellationToken);
        var currentWeekStart = GetMondayOfWeek(DateOnly.FromDateTime(DateTime.Today));
        var firstWeekStart = currentWeekStart.AddDays(-7 * (weekCount - 1));

        var days = await _workDayRepository.GetByDateRangeAsync(firstWeekStart, currentWeekStart.AddDays(6), cancellationToken);
        var byDate = days.ToDictionary(d => d.Date);

        var result = new List<WeekBalancePoint>();
        for (var i = 0; i < weekCount; i++)
        {
            var weekStart = firstWeekStart.AddDays(7 * i);
            var totals = ComputeWeekTotals(byDate, schedule, weekStart);
            var weekStartDateTime = weekStart.ToDateTime(TimeOnly.MinValue);
            result.Add(new WeekBalancePoint(
                ISOWeek.GetYear(weekStartDateTime),
                ISOWeek.GetWeekOfYear(weekStartDateTime),
                weekStart,
                totals.Overtime - totals.Owed));
        }

        return result;
    }

    private static DateOnly GetMondayOfWeek(DateOnly date) => date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

    private static (TimeSpan Worked, TimeSpan Expected, TimeSpan Overtime, TimeSpan Owed) ComputeWeekTotals(
        IReadOnlyDictionary<DateOnly, WorkDay> byDate, WeeklySchedule schedule, DateOnly weekStart)
    {
        var worked = TimeSpan.Zero;
        var expected = TimeSpan.Zero;
        var overtime = TimeSpan.Zero;
        var owed = TimeSpan.Zero;

        for (var date = weekStart; date < weekStart.AddDays(7); date = date.AddDays(1))
        {
            var dayExpected = schedule.GetExpectedDuration(date.DayOfWeek);
            expected += dayExpected;

            if (!byDate.TryGetValue(date, out var day))
                continue;

            var dayWorked = day.WorkedDuration;
            worked += dayWorked;
            if (dayWorked > dayExpected) overtime += dayWorked - dayExpected;
            else if (dayWorked < dayExpected) owed += dayExpected - dayWorked;
        }

        return (worked, expected, overtime, owed);
    }
}
