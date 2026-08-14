using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace TimeSmart.Desktop.Converters;

public sealed class PercentToStarLengthConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var percent = value is double d ? Math.Max(0, d) : 0;
        return new GridLength(percent <= 0 ? 0.0001 : percent, GridUnitType.Star);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
