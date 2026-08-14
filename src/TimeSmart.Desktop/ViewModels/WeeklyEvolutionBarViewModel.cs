using TimeSmart.Application;

namespace TimeSmart.Desktop.ViewModels;

public sealed class WeeklyEvolutionBarViewModel
{
    private const double MaxAbsHours = 10.0;
    private const double ZoneHeightPx = 96.0;

    public string WeekLabel { get; }
    public bool IsCurrentWeek { get; }
    public bool IsPositive { get; }
    public string BalanceLabel { get; }
    public double PositiveBarHeight { get; }
    public double NegativeBarHeight { get; }

    public WeeklyEvolutionBarViewModel(WeekBalancePoint point, bool isCurrentWeek)
    {
        WeekLabel = $"S{point.IsoWeek:00}";
        IsCurrentWeek = isCurrentWeek;
        IsPositive = point.Balance >= TimeSpan.Zero;
        BalanceLabel = DurationFormatter.FormatSigned(point.Balance);

        var clampedHours = Math.Min(Math.Abs(point.Balance.TotalHours), MaxAbsHours);
        var px = clampedHours / MaxAbsHours * ZoneHeightPx;
        PositiveBarHeight = point.Balance > TimeSpan.Zero ? px : 0;
        NegativeBarHeight = point.Balance < TimeSpan.Zero ? px : 0;
    }
}
