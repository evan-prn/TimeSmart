using System.Globalization;
using System.Text.RegularExpressions;
using Avalonia.Data;
using Avalonia.Data.Converters;

namespace TimeSmart.Desktop.Converters;

/// <summary>
/// Relie un champ de saisie texte a une heure typee.
/// </summary>
/// <remarks>
/// La maquette utilise de simples champs texte, pas un selecteur d'heure, et accepte
/// plusieurs graphies : <c>8:30</c>, <c>8h30</c>, <c>8.30</c>, <c>0830</c>. On reprend
/// telle quelle son expression reguliere pour que la saisie se comporte pareil.
/// </remarks>
public sealed partial class TimeTextConverter : IValueConverter
{
    public static readonly TimeTextConverter Instance = new();

    [GeneratedRegex(@"^(\d{1,2})[:hH.]?(\d{2})$")]
    private static partial Regex MotifHeure();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is DateTime moment ? moment.ToString("HH:mm", CultureInfo.InvariantCulture) : string.Empty;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var texte = (value as string)?.Trim();
        if (string.IsNullOrEmpty(texte))
            return null;

        var correspondance = MotifHeure().Match(texte);
        if (!correspondance.Success)
            return BindingOperations.DoNothing;

        var heures = int.Parse(correspondance.Groups[1].Value, CultureInfo.InvariantCulture);
        var minutes = int.Parse(correspondance.Groups[2].Value, CultureInfo.InvariantCulture);
        if (heures > 23 || minutes > 59)
            return BindingOperations.DoNothing;

        // Les ViewModels raisonnent en DateTime pour rester compatibles avec le modele
        // existant : seule la partie horaire est signifiante.
        return DateTime.Today.AddHours(heures).AddMinutes(minutes);
    }
}
