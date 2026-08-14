using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using TimeSmart.Domain;

namespace TimeSmart.Desktop.Converters;

public sealed class WorkDayStatusToChipForegroundConverter : IValueConverter
{
    private static readonly SolidColorBrush OkBrush = new(Color.FromRgb(0x1F, 0x61, 0x3C));
    private static readonly SolidColorBrush SupBrush = new(Color.FromRgb(0x8B, 0x55, 0x1C));
    private static readonly SolidColorBrush DueBrush = new(Color.FromRgb(0x69, 0x6C, 0x70));
    private static readonly SolidColorBrush NoneBrush = new(Color.FromRgb(0x9A, 0x9F, 0xA5));

    static WorkDayStatusToChipForegroundConverter()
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
