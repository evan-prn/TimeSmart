namespace TimeSmart.Application;

public sealed record WorkSummary(
    TimeSpan TotalWorked,
    TimeSpan TotalOvertime,
    TimeSpan TotalOwed,
    TimeSpan Balance);
