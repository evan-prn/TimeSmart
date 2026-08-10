namespace TimeSmart.Domain;

public sealed class TimeEntry
{
    public Guid Id { get; }
    public string Description { get; private set; }
    public DateTimeOffset StartedAt { get; }
    public DateTimeOffset? EndedAt { get; private set; }

    public TimeEntry(Guid id, string description, DateTimeOffset startedAt)
    {
        Id = id;
        Description = description;
        StartedAt = startedAt;
    }

    public bool IsRunning => EndedAt is null;

    public TimeSpan? Duration => EndedAt is null ? null : EndedAt.Value - StartedAt;

    public void Stop(DateTimeOffset endedAt)
    {
        if (endedAt < StartedAt)
            throw new ArgumentOutOfRangeException(nameof(endedAt), "La fin ne peut pas précéder le début.");

        EndedAt = endedAt;
    }

    public void Rename(string description)
    {
        Description = description;
    }
}
