namespace TimeSmart.Application;

public sealed record DashboardStats(
    TimeSpan TotalWorked,
    DateOnly? FirstEntryDate,
    int DaysRecordedCount,
    TimeSpan TotalOvertime,
    TimeSpan OvertimeDeltaVsLastWeek,
    TimeSpan TotalOwed,
    int IncompleteDaysCount,
    TimeSpan Balance,
    bool IsBalanceNonNegative);
