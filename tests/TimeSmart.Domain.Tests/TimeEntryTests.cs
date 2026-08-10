using TimeSmart.Domain;

namespace TimeSmart.Domain.Tests;

public class TimeEntryTests
{
    [Fact]
    public void IsRunning_WhenJustCreated_IsTrue()
    {
        var entry = new TimeEntry(Guid.NewGuid(), "Rédaction dossier", DateTimeOffset.UtcNow);

        Assert.True(entry.IsRunning);
        Assert.Null(entry.Duration);
    }

    [Fact]
    public void Stop_AfterStart_ComputesDuration()
    {
        var start = new DateTimeOffset(2026, 8, 10, 9, 0, 0, TimeSpan.Zero);
        var entry = new TimeEntry(Guid.NewGuid(), "Rédaction dossier", start);

        entry.Stop(start.AddMinutes(30));

        Assert.False(entry.IsRunning);
        Assert.Equal(TimeSpan.FromMinutes(30), entry.Duration);
    }

    [Fact]
    public void Stop_BeforeStart_Throws()
    {
        var start = new DateTimeOffset(2026, 8, 10, 9, 0, 0, TimeSpan.Zero);
        var entry = new TimeEntry(Guid.NewGuid(), "Rédaction dossier", start);

        Assert.Throws<ArgumentOutOfRangeException>(() => entry.Stop(start.AddMinutes(-1)));
    }
}
