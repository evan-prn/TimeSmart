namespace TimeSmart.Application;

public sealed record WeeklyBreakdown(
    DateOnly WeekStart,
    DateOnly WeekEnd,
    int IsoYear,
    int IsoWeek,
    TimeSpan TotalWorked,
    TimeSpan TotalExpected,
    TimeSpan Overtime,
    TimeSpan Owed)
{
    public TimeSpan Balance => Overtime - Owed;
}
