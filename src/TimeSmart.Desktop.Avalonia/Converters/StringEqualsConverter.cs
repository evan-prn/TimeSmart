using System.Globalization;
using Avalonia.Data.Converters;

namespace TimeSmart.Desktop.Converters;

/// <summary>
/// Vrai si la valeur liee est egale au parametre du convertisseur.
/// </summary>
/// <remarks>
/// Sert a activer une classe de style depuis un identifiant textuel, par exemple
/// <c>Classes.active="{Binding ActiveNav, Converter={x:Static ...}, ConverterParameter=cal}"</c>.
/// </remarks>
public sealed class StringEqualsConverter : IValueConverter
{
    public static readonly StringEqualsConverter Instance = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        string.Equals(value as string, parameter as string, StringComparison.Ordinal);

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
