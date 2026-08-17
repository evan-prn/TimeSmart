using TimeSmart.Domain;

namespace TimeSmart.Application;

/// <summary>
/// Calcule les agrégats de la vue Statistiques.
/// </summary>
/// <remarks>
/// Les moyennes ne portent que sur les journées effectivement saisies. Diviser par le
/// nombre de jours du calendrier ferait chuter la moyenne à chaque week-end et à chaque
/// congé, et ne dirait plus rien de la façon dont les journées se déroulent.
/// </remarks>
public sealed class WorkStatisticsService
{
    private const int NombreDeMois = 12;

    private readonly IWorkDayRepository _workDayRepository;
    private readonly IWeeklyScheduleRepository _scheduleRepository;

    public WorkStatisticsService(
        IWorkDayRepository workDayRepository, IWeeklyScheduleRepository scheduleRepository)
    {
        _workDayRepository = workDayRepository;
        _scheduleRepository = scheduleRepository;
    }

    public async Task<WorkStatistics> GetAsync(CancellationToken cancellationToken = default)
    {
        var jours = await _workDayRepository.GetAllAsync(cancellationToken);
        var schedule = await _scheduleRepository.GetAsync(cancellationToken);

        if (jours.Count == 0)
            return new WorkStatistics(0, TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero, null,
                TimeSpan.Zero, MoyennesParJour([]), MoisRecents([], schedule));

        var total = jours.Aggregate(TimeSpan.Zero, (somme, j) => somme + j.WorkedDuration);
        var plusLongue = jours.MaxBy(j => j.WorkedDuration)!;

        // Moyenne hebdomadaire : on compte les semaines distinctes réellement travaillées,
        // pas la durée écoulée. Une interruption de deux mois ne doit pas diviser la
        // moyenne par trois.
        var nombreDeSemaines = jours
            .Select(j => j.Date.AddDays(-(((int)j.Date.DayOfWeek + 6) % 7)))
            .Distinct()
            .Count();

        return new WorkStatistics(
            jours.Count,
            total,
            TimeSpan.FromTicks(total.Ticks / jours.Count),
            plusLongue.WorkedDuration,
            plusLongue.Date,
            nombreDeSemaines > 0 ? TimeSpan.FromTicks(total.Ticks / nombreDeSemaines) : TimeSpan.Zero,
            MoyennesParJour(jours),
            MoisRecents(jours, schedule));
    }

    private static IReadOnlyList<WeekdayAverage> MoyennesParJour(IReadOnlyList<WorkDay> jours)
    {
        // Ordre français : la semaine commence le lundi.
        DayOfWeek[] ordre =
        [
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
            DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday,
        ];

        return ordre.Select(jour =>
        {
            var duJour = jours.Where(j => j.Date.DayOfWeek == jour).ToArray();
            if (duJour.Length == 0)
                return new WeekdayAverage(jour, TimeSpan.Zero, 0);

            var somme = duJour.Aggregate(TimeSpan.Zero, (total, j) => total + j.WorkedDuration);
            return new WeekdayAverage(jour, TimeSpan.FromTicks(somme.Ticks / duJour.Length), duJour.Length);
        }).ToArray();
    }

    private static IReadOnlyList<MonthlyTotal> MoisRecents(
        IReadOnlyList<WorkDay> jours, WeeklySchedule schedule)
    {
        var aujourdhui = DateOnly.FromDateTime(DateTime.Today);
        var premierMois = new DateOnly(aujourdhui.Year, aujourdhui.Month, 1).AddMonths(-(NombreDeMois - 1));

        var resultats = new List<MonthlyTotal>(NombreDeMois);
        for (var i = 0; i < NombreDeMois; i++)
        {
            var debut = premierMois.AddMonths(i);
            var fin = debut.AddMonths(1).AddDays(-1);
            var duMois = jours.Where(j => j.Date >= debut && j.Date <= fin).ToArray();

            var travaille = duMois.Aggregate(TimeSpan.Zero, (total, j) => total + j.WorkedDuration);
            var attendu = duMois.Aggregate(
                TimeSpan.Zero, (total, j) => total + schedule.GetExpectedDuration(j.Date.DayOfWeek));

            resultats.Add(new MonthlyTotal(debut, travaille, attendu, duMois.Length));
        }

        return resultats;
    }
}
