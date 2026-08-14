using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using TimeSmart.Domain;

namespace TimeSmart.Desktop.Converters;

public sealed class WorkDayStatusToChipBackgroundConverter : IValueConverter
{
    private static readonly SolidColorBrush OkBrush = new(Color.FromRgb(0xE1, 0xF8, 0xE8));
    private static readonly SolidColorBrush SupBrush = new(Color.FromRgb(0xFF, 0xF2, 0xD5));
    private static readonly SolidColorBrush DueBrush = new(Color.FromRgb(0xF1, 0xF2, 0xF4));
    private static readonly SolidColorBrush NoneBrush = new(Color.FromRgb(0xFF, 0xFF, 0xFF));

    static WorkDayStatusToChipBackgroundConverter()
    {
        OkBrush.Freeze();
        SupBrush.Freeze();
        DueBrush.Freeze();
        NoneBrush.Freeze();
    }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => (value as WorkDayStatus?) switch
        {
            WorkDayStatus.OnTarget => OkBrush,
            WorkDayStatus.Overtime => SupBrush,
            WorkDayStatus.Deficit => DueBrush,
            _ => NoneBrush,
        };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
