using System.Globalization;
using TimeSmart.Domain;

namespace TimeSmart.Application;

public sealed class WorkSummaryService
{
    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    private readonly IWorkDayRepository _workDayRepository;
    private readonly IWeeklyScheduleRepository _scheduleRepository;
    private readonly IAppPreferencesRepository _preferencesRepository;

    public WorkSummaryService(
        IWorkDayRepository workDayRepository,
        IWeeklyScheduleRepository scheduleRepository,
        IAppPreferencesRepository preferencesRepository)
    {
        _workDayRepository = workDayRepository;
        _scheduleRepository = scheduleRepository;
        _preferencesRepository = preferencesRepository;
    }

    /// <summary>
    /// Journées entrant dans le calcul du solde, selon le réglage de report mensuel.
    /// </summary>
    /// <remarks>
    /// Report activé : le solde cumule depuis la première saisie, un dépassement de
    /// mars compense encore un déficit d'octobre. Report désactivé : chaque mois repart
    /// de zéro, ce qui correspond aux contrats où les heures non reprises sont perdues
    /// ou payées à la fin du mois.
    /// </remarks>
    private async Task<IReadOnlyList<WorkDay>> GetDaysInBalanceScopeAsync(CancellationToken cancellationToken)
    {
        var preferences = await _preferencesRepository.GetAsync(cancellationToken);
        if (preferences.CarryOverBalanceMonthly)
            return await _workDayRepository.GetAllAsync(cancellationToken);

        var today = DateOnly.FromDateTime(DateTime.Today);
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        return await _workDayRepository.GetByDateRangeAsync(
            monthStart, monthStart.AddMonths(1).AddDays(-1), cancellationToken);
    }

    public async Task<WorkSummary> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var schedule = await _scheduleRepository.GetAsync(cancellationToken);
        var days = await GetDaysInBalanceScopeAsync(cancellationToken);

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
        // Même périmètre que le solde : afficher « 238 journées » à côté d'un solde
        // qui n'en compte que 18 serait incohérent.
        var days = await GetDaysInBalanceScopeAsync(cancellationToken);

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

    /// <summary>Évolution du solde sur la période demandée, en semaines ou en mois.</summary>
    public async Task<IReadOnlyList<BalanceTrendPoint>> GetBalanceTrendAsync(
        BalanceTrendRange range, CancellationToken cancellationToken = default)
    {
        var schedule = await _scheduleRepository.GetAsync(cancellationToken);
        var today = DateOnly.FromDateTime(DateTime.Today);

        return range switch
        {
            BalanceTrendRange.Year => await MonthlyTrendAsync(schedule, today, 12, cancellationToken),
            BalanceTrendRange.ThreeMonths => await WeeklyTrendAsync(schedule, today, 13, cancellationToken),
            _ => await WeeklyTrendAsync(schedule, today, 8, cancellationToken),
        };
    }

    private async Task<IReadOnlyList<BalanceTrendPoint>> WeeklyTrendAsync(
        WeeklySchedule schedule, DateOnly today, int weekCount, CancellationToken cancellationToken)
    {
        var currentWeekStart = GetMondayOfWeek(today);
        var firstWeekStart = currentWeekStart.AddDays(-7 * (weekCount - 1));

        var days = await _workDayRepository.GetByDateRangeAsync(
            firstWeekStart, currentWeekStart.AddDays(6), cancellationToken);
        var byDate = days.ToDictionary(d => d.Date);

        var result = new List<BalanceTrendPoint>(weekCount);
        for (var i = 0; i < weekCount; i++)
        {
            var weekStart = firstWeekStart.AddDays(7 * i);
            var totals = ComputeWeekTotals(byDate, schedule, weekStart);
            var semaine = ISOWeek.GetWeekOfYear(weekStart.ToDateTime(TimeOnly.MinValue));
            result.Add(new BalanceTrendPoint($"S{semaine:00}", weekStart, totals.Overtime - totals.Owed));
        }

        return result;
    }

    private async Task<IReadOnlyList<BalanceTrendPoint>> MonthlyTrendAsync(
        WeeklySchedule schedule, DateOnly today, int monthCount, CancellationToken cancellationToken)
    {
        var currentMonthStart = new DateOnly(today.Year, today.Month, 1);
        var firstMonthStart = currentMonthStart.AddMonths(-(monthCount - 1));

        var days = await _workDayRepository.GetByDateRangeAsync(
            firstMonthStart, currentMonthStart.AddMonths(1).AddDays(-1), cancellationToken);
        var byDate = days.ToDictionary(d => d.Date);

        var result = new List<BalanceTrendPoint>(monthCount);
        for (var i = 0; i < monthCount; i++)
        {
            var monthStart = firstMonthStart.AddMonths(i);
            var monthEnd = monthStart.AddMonths(1).AddDays(-1);

            var overtime = TimeSpan.Zero;
            var owed = TimeSpan.Zero;
            for (var date = monthStart; date <= monthEnd; date = date.AddDays(1))
            {
                var expected = schedule.GetExpectedDuration(date.DayOfWeek);
                if (!byDate.TryGetValue(date, out var day))
                    continue;

                var worked = day.WorkedDuration;
                if (worked > expected) overtime += worked - expected;
                else if (worked < expected) owed += expected - worked;
            }

            // Trois lettres suffisent : douze mois écrits en entier ne tiendraient pas
            // dans la largeur du graphe.
            var libelle = monthStart.ToDateTime(TimeOnly.MinValue).ToString("MMM", French);
            result.Add(new BalanceTrendPoint(libelle.TrimEnd('.'), monthStart, overtime - owed));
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
