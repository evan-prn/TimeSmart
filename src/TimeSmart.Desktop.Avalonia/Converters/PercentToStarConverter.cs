using System.Globalization;
using Avalonia.Controls;
using Avalonia.Data.Converters;

namespace TimeSmart.Desktop.Converters;

/// <summary>
/// Transforme un pourcentage (0-100) en largeur proportionnelle de colonne.
/// </summary>
/// <remarks>
/// La maquette exprime ses jauges en pourcentage CSS. Une grille dont les colonnes
/// sont en etoile reproduit exactement ce comportement, y compris au redimensionnement,
/// la ou une largeur en pixels aurait fige la proportion.
///
/// Une jauge se compose donc de deux colonnes complementaires : la portion remplie,
/// et le reste obtenu avec le parametre <c>reste</c>.
/// </remarks>
public sealed class PercentToStarConverter : IValueConverter
{
    public static readonly PercentToStarConverter Instance = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var pourcentage = value switch
        {
            double d when !double.IsNaN(d) => d,
            int i => i,
            _ => 0d,
        };

        pourcentage = Math.Clamp(pourcentage, 0, 100);
        if (string.Equals(parameter as string, "reste", StringComparison.Ordinal))
            pourcentage = 100 - pourcentage;

        return new GridLength(pourcentage, GridUnitType.Star);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
