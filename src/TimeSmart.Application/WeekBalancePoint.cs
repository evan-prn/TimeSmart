namespace TimeSmart.Application;

public sealed record WeekBalancePoint(int IsoYear, int IsoWeek, DateOnly WeekStart, TimeSpan Balance);
