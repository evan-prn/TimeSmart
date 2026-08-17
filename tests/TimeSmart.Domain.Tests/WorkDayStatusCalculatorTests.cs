using TimeSmart.Domain;

namespace TimeSmart.Domain.Tests;

public class WorkDayStatusCalculatorTests
{
    [Fact]
    public void NoEntry_ExpectedZero_IsRestDay()
    {
        var status = WorkDayStatusCalculator.Compute(TimeSpan.Zero, entry: null);

        Assert.Equal(WorkDayStatus.RestDay, status);
    }

    [Fact]
    public void NoEntry_ExpectedPositive_IsPending()
    {
        var status = WorkDayStatusCalculator.Compute(TimeSpan.FromHours(7), entry: null);

        Assert.Equal(WorkDayStatus.Pending, status);
    }

    [Fact]
    public void Entry_WorkedEqualsExpected_IsOnTarget()
    {
        var entry = new WorkDay(Guid.NewGuid(), new DateOnly(2026, 8, 10),
            new TimeOnly(9, 0), new TimeOnly(17, 0), TimeSpan.Zero);

        var status = WorkDayStatusCalculator.Compute(TimeSpan.FromHours(8), entry);

        Assert.Equal(WorkDayStatus.OnTarget, status);
    }

    [Fact]
    public void Entry_WorkedMoreThanExpected_IsOvertime()
    {
        var entry = new WorkDay(Guid.NewGuid(), new DateOnly(2026, 8, 10),
            new TimeOnly(9, 0), new TimeOnly(18, 0), TimeSpan.Zero);

        var status = WorkDayStatusCalculator.Compute(TimeSpan.FromHours(7), entry);

        Assert.Equal(WorkDayStatus.Overtime, status);
    }

    [Fact]
    public void Entry_WorkedLessThanExpected_IsDeficit()
    {
        var entry = new WorkDay(Guid.NewGuid(), new DateOnly(2026, 8, 10),
            new TimeOnly(9, 0), new TimeOnly(15, 0), TimeSpan.Zero);

        var status = WorkDayStatusCalculator.Compute(TimeSpan.FromHours(7), entry);

        Assert.Equal(WorkDayStatus.Deficit, status);
    }

    [Fact]
    public void Entry_OnZeroExpectedDay_FallsThroughToOvertime()
    {
        // Non-régression : une saisie un week-end (0h prévue) ne doit jamais rester "RestDay",
        // elle doit retomber dans la logique normale et donner Overtime.
        var entry = new WorkDay(Guid.NewGuid(), new DateOnly(2026, 8, 15),
            new TimeOnly(10, 0), new TimeOnly(13, 0), TimeSpan.Zero);

        var status = WorkDayStatusCalculator.Compute(TimeSpan.Zero, entry);

        Assert.Equal(WorkDayStatus.Overtime, status);
    }
}
