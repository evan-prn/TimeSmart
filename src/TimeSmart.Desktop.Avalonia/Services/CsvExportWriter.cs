using System.Globalization;
using System.Text;
using TimeSmart.Application;
using TimeSmart.Domain;

namespace TimeSmart.Desktop.Services;

/// <summary>
/// Écrit les journées saisies dans un CSV lisible par un tableur français.
/// </summary>
/// <remarks>
/// Trois choix dictés par la destination réelle du fichier, un tableur et non un
/// programme :
///
/// le séparateur est le point-virgule, parce qu'Excel en configuration française
/// attend celui-là et afficherait tout dans une seule colonne avec la virgule ;
///
/// l'encodage porte une marque d'ordre des octets, sans laquelle Excel lit l'UTF-8
/// comme du texte latin et affiche « journée » au lieu de « journée » ;
///
/// les durées sont en heures décimales et non en heures et minutes, parce qu'une
/// colonne « 7h30 » n'est pas sommable alors qu'une colonne « 7,5 » l'est. C'est aussi
/// la forme attendue par la plupart des logiciels de paie.
/// </remarks>
public static class CsvExportWriter
{
    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");
    private const char Separateur = ';';

    public static async Task WriteAsync(
        string path, IReadOnlyList<WorkDayExportRow> rows, CancellationToken cancellationToken = default)
    {
        var contenu = new StringBuilder();

        contenu.AppendLine(string.Join(Separateur,
            "Date", "Jour", "Début", "Fin", "Pause (h)", "Travaillé (h)",
            "Prévu (h)", "Écart (h)", "Statut", "Note"));

        foreach (var row in rows)
        {
            contenu.AppendLine(string.Join(Separateur,
                row.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                Echapper(French.DateTimeFormat.GetDayName(row.Date.DayOfWeek)),
                row.StartTime.ToString("HH\\:mm", CultureInfo.InvariantCulture),
                row.EndTime.ToString("HH\\:mm", CultureInfo.InvariantCulture),
                Heures(row.BreakDuration),
                Heures(row.WorkedDuration),
                Heures(row.ExpectedDuration),
                Heures(row.Delta),
                Echapper(Libelle(row.Status)),
                Echapper(row.Note ?? string.Empty)));
        }

        await File.WriteAllTextAsync(path, contenu.ToString(), new UTF8Encoding(true), cancellationToken);
    }

    private static string Heures(TimeSpan duree) =>
        duree.TotalHours.ToString("0.00", French);

    // Un point-virgule, un guillemet ou un retour à la ligne dans une note casserait la
    // structure du fichier : on applique l'échappement CSV standard.
    private static string Echapper(string valeur)
    {
        if (!valeur.Contains(Separateur) && !valeur.Contains('"') && !valeur.Contains('\n'))
            return valeur;

        return '"' + valeur.Replace("\"", "\"\"") + '"';
    }

    private static string Libelle(WorkDayStatus statut) => statut switch
    {
        WorkDayStatus.OnTarget => "Journée complète",
        WorkDayStatus.Overtime => "Heures supplémentaires",
        WorkDayStatus.Deficit => "Heures à devoir",
        WorkDayStatus.RestDay => "Jour de repos",
        _ => "Non saisie",
    };
}
