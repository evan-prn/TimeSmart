using TimeSmart.Domain;

namespace TimeSmart.Domain.Tests;

public class WeeklyScheduleTests
{
    [Fact]
    public void CreateDefault_Is7HoursWeekdaysAndZeroWeekend()
    {
        var schedule = WeeklySchedule.CreateDefault(WeeklySchedule.SingletonId);

        Assert.Equal(TimeSpan.FromHours(7), schedule.GetExpectedDuration(DayOfWeek.Monday));
        Assert.Equal(TimeSpan.FromHours(7), schedule.GetExpectedDuration(DayOfWeek.Friday));
        Assert.Equal(TimeSpan.Zero, schedule.GetExpectedDuration(DayOfWeek.Saturday));
        Assert.Equal(TimeSpan.Zero, schedule.GetExpectedDuration(DayOfWeek.Sunday));
    }

    [Fact]
    public void Update_NegativeDuration_Throws()
    {
        var schedule = WeeklySchedule.CreateDefault(WeeklySchedule.SingletonId);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            schedule.Update(TimeSpan.FromHours(-1), TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero,
                TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero));
    }

    [Fact]
    public void Update_MoreThan24Hours_Throws()
    {
        var schedule = WeeklySchedule.CreateDefault(WeeklySchedule.SingletonId);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            schedule.Update(TimeSpan.FromHours(25), TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero,
                TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero));
    }

    [Fact]
    public void Update_ValidValues_UpdatesExpectedDurations()
    {
        var schedule = WeeklySchedule.CreateDefault(WeeklySchedule.SingletonId);

        schedule.Update(
            TimeSpan.FromHours(8), TimeSpan.FromHours(8), TimeSpan.FromHours(8), TimeSpan.FromHours(8),
            TimeSpan.FromHours(6), TimeSpan.Zero, TimeSpan.Zero);

        Assert.Equal(TimeSpan.FromHours(8), schedule.GetExpectedDuration(DayOfWeek.Monday));
        Assert.Equal(TimeSpan.FromHours(6), schedule.GetExpectedDuration(DayOfWeek.Friday));
    }
}
