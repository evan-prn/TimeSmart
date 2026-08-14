using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using TimeSmart.Domain;

namespace TimeSmart.Desktop.Converters;

public sealed class WorkDayStatusToBrushConverter : IValueConverter
{
    // Mêmes teintes pastel que les pastilles de statut (Ok/Sup/Due), converties depuis la
    // palette OKLCH du mockup, pour que le calendrier reste visuellement cohérent avec le reste
    // du tableau de bord.
    private static readonly SolidColorBrush OnTargetBrush = new(Color.FromRgb(0xE1, 0xF8, 0xE8));
    private static readonly SolidColorBrush OvertimeBrush = new(Color.FromRgb(0xFF, 0xF2, 0xD5));
    private static readonly SolidColorBrush PendingBrush = new(Color.FromRgb(0xFF, 0xFF, 0xFF));
    private static readonly SolidColorBrush DeficitBrush = new(Color.FromRgb(0xF1, 0xF2, 0xF4));
    // Aligné le 2026-08-11 sur le mockup (oklch(0.975 0.003 255), quasi-blanc) : la teinte
    // bleu-gris distincte (#F6F8FA) qui repérait les week-ends d'un coup d'œil a été abandonnée
    // sur demande explicite d'Evan pour une fidélité stricte au design.
    private static readonly SolidColorBrush RestDayBrush = new(Color.FromRgb(0xF6, 0xF7, 0xF8));

    static WorkDayStatusToBrushConverter()
    {
        OnTargetBrush.Freeze();
        OvertimeBrush.Freeze();
        PendingBrush.Freeze();
        DeficitBrush.Freeze();
        RestDayBrush.Freeze();
    }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return (value as WorkDayStatus?) switch
        {
            WorkDayStatus.OnTarget => OnTargetBrush,
            WorkDayStatus.Overtime => OvertimeBrush,
            WorkDayStatus.Deficit => DeficitBrush,
            WorkDayStatus.RestDay => RestDayBrush,
            _ => PendingBrush,
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
