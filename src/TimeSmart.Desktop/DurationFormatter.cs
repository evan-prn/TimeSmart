namespace TimeSmart.Desktop;

public static class DurationFormatter
{
    public static string Format(TimeSpan duration)
    {
        var sign = duration < TimeSpan.Zero ? "-" : "";
        var absolute = duration.Duration();
        return $"{sign}{(int)absolute.TotalHours}h{absolute.Minutes:00}";
    }

    public static string FormatSigned(TimeSpan duration) =>
        duration < TimeSpan.Zero ? Format(duration) : $"+{Format(duration)}";
}
