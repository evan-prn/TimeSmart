using TimeSmart.Domain;

namespace TimeSmart.Application;

public sealed record WorkDayCalendarEntry(
    DateOnly Date,
    TimeSpan ExpectedDuration,
    TimeOnly? StartTime,
    TimeOnly? EndTime,
    TimeSpan? BreakDuration,
    TimeSpan? WorkedDuration,
    WorkDayStatus Status,
    Guid? WorkDayId,
    string? Note);
