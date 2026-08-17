using System.Globalization;
using TimeSmart.Domain;

namespace TimeSmart.Desktop;

/// <summary>
/// Met en forme les durées, selon la maquette et selon le format choisi dans les réglages.
/// </summary>
/// <remarks>
/// TimeSmart.dc.html utilise trois écritures distinctes, et le choix n'est pas anodin :
/// les valeurs mises en avant (cartes du tableau de bord, total de la semaine) sont
/// aérées, alors que les valeurs compactes (cases du calendrier, récapitulatif de
/// saisie) sont collées. Les valeurs signées sont en plus alignées sur deux chiffres
/// d'heures, pour que le solde reste stable quand il passe d'une heure à dix.
///
/// Le signe négatif est le vrai signe moins U+2212, pas un trait d'union : dans une
/// police à chasse fixe il a la même largeur que le plus, ce qui garde les colonnes
/// de chiffres alignées.
///
/// <see cref="CurrentFormat"/> est un état global, ce qui se discute. Le format est un
/// réglage unique pour toute l'application, lu par une trentaine de liaisons dans une
/// dizaine de vues : le passer en dépendance injectée aurait alourdi chaque ViewModel
/// pour un réglage qui change une fois par an. Il n'est écrit qu'au démarrage et à
/// l'enregistrement des paramètres, jamais pendant un rendu.
/// </remarks>
public static class DurationFormatter
{
    private const string Moins = "−";

    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    /// <summary>Écriture des durées dans toute l'application.</summary>
    public static DurationDisplayFormat CurrentFormat { get; set; } = DurationDisplayFormat.HoursMinutes;

    /// <summary>Format compact : <c>8h00</c>, ou <c>8,00</c> en décimal.</summary>
    public static string Format(TimeSpan duration)
    {
        if (CurrentFormat == DurationDisplayFormat.Decimal)
            return Decimale(duration, signeExplicite: false);

        var absolue = duration.Duration();
        return $"{Signe(duration)}{(int)absolue.TotalHours}h{absolue.Minutes:00}";
    }

    /// <summary>Format aéré : <c>128h 30</c>. Identique au compact en décimal.</summary>
    public static string FormatWide(TimeSpan duration)
    {
        if (CurrentFormat == DurationDisplayFormat.Decimal)
            return Decimale(duration, signeExplicite: false);

        var absolue = duration.Duration();
        return $"{Signe(duration)}{(int)absolue.TotalHours}h {absolue.Minutes:00}";
    }

    /// <summary>Format compact signé : <c>+9h30</c>. Étiquettes du graphe d'évolution.</summary>
    public static string FormatSigned(TimeSpan duration)
    {
        if (CurrentFormat == DurationDisplayFormat.Decimal)
            return Decimale(duration, signeExplicite: true);

        return duration < TimeSpan.Zero ? Format(duration) : $"+{Format(duration)}";
    }

    /// <summary>Format aéré signé : <c>+09h 30</c>. Solde, heures supplémentaires, écart.</summary>
    public static string FormatSignedWide(TimeSpan duration)
    {
        if (CurrentFormat == DurationDisplayFormat.Decimal)
            return Decimale(duration, signeExplicite: true);

        var absolue = duration.Duration();
        var signe = duration < TimeSpan.Zero ? Moins : "+";
        return $"{signe}{(int)absolue.TotalHours:00}h {absolue.Minutes:00}";
    }

    // En décimal la distinction aéré/compact n'a plus d'objet : il n'y a plus deux
    // nombres à séparer, seulement des centièmes d'heure.
    private static string Decimale(TimeSpan duration, bool signeExplicite)
    {
        var absolue = duration.Duration();
        var valeur = absolue.TotalHours.ToString("0.00", French);
        var signe = duration < TimeSpan.Zero ? Moins : (signeExplicite ? "+" : "");
        return signe + valeur;
    }

    private static string Signe(TimeSpan duration) => duration < TimeSpan.Zero ? Moins : "";
}
