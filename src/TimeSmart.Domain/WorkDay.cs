namespace TimeSmart.Domain;

public sealed class WorkDay
{
    public Guid Id { get; }
    public DateOnly Date { get; }
    public TimeOnly StartTime { get; private set; }
    public TimeOnly EndTime { get; private set; }
    public TimeSpan BreakDuration { get; private set; }
    public string? Note { get; private set; }

    public WorkDay(Guid id, DateOnly date, TimeOnly startTime, TimeOnly endTime, TimeSpan breakDuration, string? note = null)
    {
        Id = id;
        Date = date;
        Edit(startTime, endTime, breakDuration, note);
    }

    public TimeSpan WorkedDuration => (EndTime - StartTime) - BreakDuration;

    public void Edit(TimeOnly startTime, TimeOnly endTime, TimeSpan breakDuration, string? note = null)
    {
        if (endTime <= startTime)
            throw new ArgumentOutOfRangeException(nameof(endTime), "L'heure de fin doit être postérieure à l'heure de début.");
        if (breakDuration < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(breakDuration), "La pause ne peut pas être négative.");
        if (breakDuration >= endTime - startTime)
            throw new ArgumentOutOfRangeException(nameof(breakDuration), "La pause ne peut pas dépasser la durée travaillée.");

        StartTime = startTime;
        EndTime = endTime;
        BreakDuration = breakDuration;
        Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
    }
}
