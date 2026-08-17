namespace TimeSmart.Desktop;

/// <summary>
/// Met en forme les durees exactement comme la maquette.
/// </summary>
/// <remarks>
/// TimeSmart.dc.html utilise trois formats distincts, et le choix n'est pas anodin :
/// les valeurs mises en avant (cartes du tableau de bord, total de la semaine) sont
/// aerees, alors que les valeurs compactes (cases du calendrier, recapitulatif de
/// saisie) sont collees. Les valeurs signees sont en plus alignees sur deux chiffres
/// d'heures, pour que le solde reste stable quand il passe d'une heure a dix.
///
/// Le signe negatif est le vrai signe moins U+2212, pas un trait d'union : dans une
/// police a chasse fixe il a la meme largeur que le plus, ce qui garde les colonnes
/// de chiffres alignees.
/// </remarks>
public static class DurationFormatter
{
    private const string Moins = "−";

    /// <summary>Format compact : <c>8h00</c>. Cases du calendrier, recapitulatif de saisie.</summary>
    public static string Format(TimeSpan duration)
    {
        var absolue = duration.Duration();
        return $"{Signe(duration)}{(int)absolue.TotalHours}h{absolue.Minutes:00}";
    }

    /// <summary>Format aere : <c>128h 30</c>. Cartes du tableau de bord, total hebdomadaire.</summary>
    public static string FormatWide(TimeSpan duration)
    {
        var absolue = duration.Duration();
        return $"{Signe(duration)}{(int)absolue.TotalHours}h {absolue.Minutes:00}";
    }

    /// <summary>Format compact signe : <c>+9h30</c>. Etiquettes du graphe d'evolution.</summary>
    public static string FormatSigned(TimeSpan duration) =>
        duration < TimeSpan.Zero ? Format(duration) : $"+{Format(duration)}";

    /// <summary>Format aere signe : <c>+09h 30</c>. Solde, heures supplementaires, ecart.</summary>
    public static string FormatSignedWide(TimeSpan duration)
    {
        var absolue = duration.Duration();
        var signe = duration < TimeSpan.Zero ? Moins : "+";
        return $"{signe}{(int)absolue.TotalHours:00}h {absolue.Minutes:00}";
    }

    private static string Signe(TimeSpan duration) => duration < TimeSpan.Zero ? Moins : "";
}
