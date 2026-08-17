using TimeSmart.Domain;

namespace TimeSmart.Domain.Tests;

public class WorkDayTests
{
    [Fact]
    public void WorkedDuration_ComputesFromStartEndAndBreak()
    {
        var day = new WorkDay(Guid.NewGuid(), new DateOnly(2026, 8, 10),
            new TimeOnly(9, 0), new TimeOnly(17, 30), TimeSpan.FromMinutes(30));

        Assert.Equal(TimeSpan.FromHours(8), day.WorkedDuration);
    }

    [Fact]
    public void Constructor_EndBeforeOrEqualStart_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new WorkDay(Guid.NewGuid(), new DateOnly(2026, 8, 10),
                new TimeOnly(9, 0), new TimeOnly(9, 0), TimeSpan.Zero));
    }

    [Fact]
    public void Constructor_NegativeBreak_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new WorkDay(Guid.NewGuid(), new DateOnly(2026, 8, 10),
                new TimeOnly(9, 0), new TimeOnly(17, 0), TimeSpan.FromMinutes(-1)));
    }

    [Fact]
    public void Constructor_BreakLongerThanSpan_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new WorkDay(Guid.NewGuid(), new DateOnly(2026, 8, 10),
                new TimeOnly(9, 0), new TimeOnly(10, 0), TimeSpan.FromHours(1)));
    }

    [Fact]
    public void Edit_UpdatesWorkedDuration()
    {
        var day = new WorkDay(Guid.NewGuid(), new DateOnly(2026, 8, 10),
            new TimeOnly(9, 0), new TimeOnly(17, 0), TimeSpan.Zero);

        day.Edit(new TimeOnly(8, 0), new TimeOnly(17, 0), TimeSpan.FromHours(1));

        Assert.Equal(TimeSpan.FromHours(8), day.WorkedDuration);
    }
}
