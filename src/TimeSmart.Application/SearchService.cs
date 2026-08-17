using System.Globalization;
using System.Text;
using TimeSmart.Domain;

namespace TimeSmart.Application;

/// <summary>
/// Recherche une journée par sa date ou par le contenu de sa note.
/// </summary>
/// <remarks>
/// Un seul champ pour deux intentions : on ne demande pas à l'utilisateur de choisir
/// entre « chercher une date » et « chercher un mot ». La requête est essayée comme
/// date, puis comme texte, et les deux familles de réponses sont retournées ensemble.
/// </remarks>
public sealed class SearchService
{
    private const int MaximumParFamille = 6;

    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    private readonly IWorkDayRepository _workDayRepository;
    private readonly IWeeklyScheduleRepository _scheduleRepository;

    public SearchService(IWorkDayRepository workDayRepository, IWeeklyScheduleRepository scheduleRepository)
    {
        _workDayRepository = workDayRepository;
        _scheduleRepository = scheduleRepository;
    }

    public async Task<IReadOnlyList<SearchResult>> SearchAsync(
        string? query, CancellationToken cancellationToken = default)
    {
        var requete = (query ?? string.Empty).Trim();
        if (requete.Length == 0)
            return [];

        var jours = await _workDayRepository.GetAllAsync(cancellationToken);
        var schedule = await _scheduleRepository.GetAsync(cancellationToken);
        var aujourdhui = DateOnly.FromDateTime(DateTime.Today);

        var resultats = new List<SearchResult>();
        resultats.AddRange(ChercherParDate(requete, jours, schedule, aujourdhui));
        resultats.AddRange(ChercherDansLesNotes(requete, jours));
        return resultats;
    }

    // ---------------------------------------------------------------- Dates

    private static IEnumerable<SearchResult> ChercherParDate(
        string requete, IReadOnlyList<WorkDay> jours, WeeklySchedule schedule, DateOnly aujourdhui)
    {
        var parDate = jours.ToDictionary(j => j.Date);
        var candidates = DatesCandidates(requete, aujourdhui).Distinct().Take(MaximumParFamille);

        foreach (var date in candidates)
        {
            parDate.TryGetValue(date, out var jour);
            var attendu = schedule.GetExpectedDuration(date.DayOfWeek);

            var sousTitre = jour is not null
                ? $"{Duree(jour.WorkedDuration)} travaillées sur {Duree(attendu)} prévues"
                : attendu > TimeSpan.Zero ? "Aucune saisie" : "Jour de repos";

            yield return new SearchResult(date, Titre(date), sousTitre, SearchResultKind.Date);
        }
    }

    /// <summary>
    /// Interprète la requête comme une date, de la plus précise à la plus vague.
    /// </summary>
    /// <remarks>
    /// Plusieurs écritures sont acceptées parce qu'aucune n'est évidente : on tape
    /// « 12 » en pensant au 12 du mois, « 12/08 » sans l'année, « 12 août » comme on
    /// parle, ou une date complète collée depuis ailleurs.
    /// </remarks>
    private static IEnumerable<DateOnly> DatesCandidates(string requete, DateOnly aujourdhui)
    {
        // Numéro de jour seul : le mois courant d'abord, puis le précédent, qu'on
        // consulte souvent en début de mois.
        if (requete.Length <= 2 && int.TryParse(requete, out var numero) && numero is >= 1 and <= 31)
        {
            foreach (var mois in new[] { aujourdhui, aujourdhui.AddMonths(-1) })
            {
                if (numero <= DateTime.DaysInMonth(mois.Year, mois.Month))
                    yield return new DateOnly(mois.Year, mois.Month, numero);
            }
            yield break;
        }

        var formats = new[]
        {
            "d/M", "d/M/yyyy", "d/M/yy", "d-M", "d-M-yyyy",
            "yyyy-MM-dd", "d MMMM", "d MMMM yyyy", "d MMM", "dddd d MMMM",
        };

        foreach (var format in formats)
        {
            if (!DateTime.TryParseExact(requete, format, French, DateTimeStyles.None, out var analysee))
                continue;

            // Les formats sans année tombent sur l'année en cours par défaut, ce qui est
            // le comportement attendu.
            yield return DateOnly.FromDateTime(analysee);
            yield break;
        }

        if (DateTime.TryParse(requete, French, DateTimeStyles.None, out var libre))
            yield return DateOnly.FromDateTime(libre);
    }

    // ---------------------------------------------------------------- Notes

    private static IEnumerable<SearchResult> ChercherDansLesNotes(string requete, IReadOnlyList<WorkDay> jours)
    {
        var recherche = Normaliser(requete);
        if (recherche.Length < 2)
            return [];

        return jours
            .Where(j => !string.IsNullOrWhiteSpace(j.Note) && Normaliser(j.Note!).Contains(recherche))
            .OrderByDescending(j => j.Date)
            .Take(MaximumParFamille)
            .Select(j => new SearchResult(j.Date, Titre(j.Date), j.Note!, SearchResultKind.Note))
            .ToArray();
    }

    /// <summary>
    /// Réduit un texte à sa forme comparable : sans casse ni accents.
    /// </summary>
    /// <remarks>
    /// Sans cela, chercher « reunion » ne trouverait pas « Réunion ». On tape rarement
    /// les accents dans un champ de recherche.
    /// </remarks>
    private static string Normaliser(string valeur)
    {
        var decompose = valeur.Normalize(NormalizationForm.FormD);
        var sansAccents = new StringBuilder(decompose.Length);

        foreach (var caractere in decompose)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(caractere) != UnicodeCategory.NonSpacingMark)
                sansAccents.Append(caractere);
        }

        return sansAccents.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
    }

    private static string Titre(DateOnly date)
    {
        var libelle = date.ToDateTime(TimeOnly.MinValue).ToString("dddd d MMMM yyyy", French);
        return char.ToUpperInvariant(libelle[0]) + libelle[1..];
    }

    private static string Duree(TimeSpan duree) =>
        $"{(int)duree.TotalHours}h{duree.Minutes:00}";
}
