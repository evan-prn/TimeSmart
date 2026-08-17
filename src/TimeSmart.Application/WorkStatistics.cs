namespace TimeSmart.Application;

/// <summary>Durée moyenne travaillée un jour de semaine donné.</summary>
public sealed record WeekdayAverage(DayOfWeek DayOfWeek, TimeSpan Average, int DayCount);

/// <summary>Total d'un mois, pour la vue Statistiques.</summary>
public sealed record MonthlyTotal(DateOnly Month, TimeSpan Worked, TimeSpan Expected, int DayCount);

/// <summary>
/// Agrégats de la vue Statistiques.
/// </summary>
/// <remarks>
/// Distinct de <see cref="DashboardStats"/>, qui répond à « où j'en suis aujourd'hui ».
/// Ici on répond à « comment je travaille », d'où des moyennes et des répartitions
/// plutôt que des soldes courants.
/// </remarks>
public sealed record WorkStatistics(
    int RecordedDayCount,
    TimeSpan TotalWorked,
    TimeSpan AverageDayLength,
    TimeSpan LongestDay,
    DateOnly? LongestDayDate,
    TimeSpan AverageWeek,
    IReadOnlyList<WeekdayAverage> WeekdayAverages,
    IReadOnlyList<MonthlyTotal> MonthlyTotals);
