namespace TimeSmart.Domain;

public static class WorkDayStatusCalculator
{
    public static WorkDayStatus Compute(TimeSpan expectedDuration, WorkDay? entry)
    {
        if (entry is null)
            return expectedDuration == TimeSpan.Zero ? WorkDayStatus.RestDay : WorkDayStatus.Pending;

        var worked = entry.WorkedDuration;
        if (worked == expectedDuration) return WorkDayStatus.OnTarget;
        return worked > expectedDuration ? WorkDayStatus.Overtime : WorkDayStatus.Deficit;
    }
}
