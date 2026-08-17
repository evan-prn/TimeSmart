using System.Globalization;
using TimeSmart.Domain;

namespace TimeSmart.Application;

/// <summary>
/// Calcule les signalements à présenter à l'utilisateur.
/// </summary>
/// <remarks>
/// Les alertes sont évaluées à l'ouverture de l'application et à chaque rafraîchissement,
/// pas à une heure fixe. TimeSmart n'est pas un service qui tourne en permanence : une
/// notification à 18h00 supposerait un processus résident ou une tâche planifiée
/// Windows, que l'application ne peut pas installer seule. Alerter à l'ouverture est ce
/// qu'elle sait réellement faire, et les libellés de la fenêtre Paramètres le disent.
/// </remarks>
public sealed class AlertService
{
    /// <summary>Seuil de l'alerte de solde, repris de la maquette.</summary>
    private static readonly TimeSpan SeuilSoldeNegatif = TimeSpan.FromHours(-4);

    /// <summary>Profondeur de recherche des journées oubliées.</summary>
    private const int JoursExamines = 21;

    /// <summary>Heure à partir de laquelle on considère la journée finie.</summary>
    private static readonly TimeOnly HeureDeRappel = new(18, 0);

    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    private readonly IWorkDayRepository _workDayRepository;
    private readonly IWeeklyScheduleRepository _scheduleRepository;
    private readonly IAppPreferencesRepository _preferencesRepository;
    private readonly WorkSummaryService _summaryService;
    private readonly TimeProvider _timeProvider;

    public AlertService(
        IWorkDayRepository workDayRepository,
        IWeeklyScheduleRepository scheduleRepository,
        IAppPreferencesRepository preferencesRepository,
        WorkSummaryService summaryService,
        TimeProvider timeProvider)
    {
        _workDayRepository = workDayRepository;
        _scheduleRepository = scheduleRepository;
        _preferencesRepository = preferencesRepository;
        _summaryService = summaryService;
        _timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<AppAlert>> GetAlertsAsync(CancellationToken cancellationToken = default)
    {
        var preferences = await _preferencesRepository.GetAsync(cancellationToken);
        var schedule = await _scheduleRepository.GetAsync(cancellationToken);

        var maintenant = _timeProvider.GetLocalNow();
        var aujourdhui = DateOnly.FromDateTime(maintenant.Date);

        var debut = aujourdhui.AddDays(-JoursExamines);
        var jours = await _workDayRepository.GetByDateRangeAsync(debut, aujourdhui, cancellationToken);
        var saisies = jours.Select(j => j.Date).ToHashSet();

        var alertes = new List<AppAlert>();

        if (preferences.DailyReminderEnabled)
            alertes.AddRange(RappelDuJour(schedule, saisies, aujourdhui, TimeOnly.FromDateTime(maintenant.DateTime)));

        if (preferences.ForgottenDayAlertEnabled)
            alertes.AddRange(JourneesOubliees(schedule, saisies, aujourdhui, debut));

        if (preferences.NegativeBalanceAlertEnabled)
            alertes.AddRange(await SoldeNegatifAsync(cancellationToken));

        if (preferences.WeeklySummaryEnabled)
            alertes.AddRange(await ResumeHebdomadaireAsync(aujourdhui, cancellationToken));

        return alertes;
    }

    private static IEnumerable<AppAlert> RappelDuJour(
        WeeklySchedule schedule, IReadOnlySet<DateOnly> saisies, DateOnly aujourdhui, TimeOnly heure)
    {
        if (schedule.GetExpectedDuration(aujourdhui.DayOfWeek) <= TimeSpan.Zero)
            yield break;
        if (saisies.Contains(aujourdhui))
            yield break;
        if (heure < HeureDeRappel)
            yield break;

        yield return new AppAlert(
            AlertKind.TodayNotEntered,
            "Votre journée n'est pas saisie",
            "La journée d'aujourd'hui est travaillée mais n'a pas encore été enregistrée.",
            aujourdhui);
    }

    private static IEnumerable<AppAlert> JourneesOubliees(
        WeeklySchedule schedule, IReadOnlySet<DateOnly> saisies, DateOnly aujourdhui, DateOnly debut)
    {
        var oubliees = new List<DateOnly>();
        for (var date = debut; date < aujourdhui; date = date.AddDays(1))
        {
            if (schedule.GetExpectedDuration(date.DayOfWeek) > TimeSpan.Zero && !saisies.Contains(date))
                oubliees.Add(date);
        }

        if (oubliees.Count == 0)
            yield break;

        // On pointe la plus ancienne : c'est celle qu'on risque de ne plus savoir
        // reconstituer, et la traiter fait avancer la pile dans le bon sens.
        var plusAncienne = oubliees[0];
        var message = oubliees.Count == 1
            ? $"Le {Jour(plusAncienne)} est travaillé et n'a jamais été saisi."
            : $"{oubliees.Count} journées travaillées n'ont pas été saisies, la plus ancienne étant le {Jour(plusAncienne)}.";

        yield return new AppAlert(AlertKind.ForgottenDays, "Journées oubliées", message, plusAncienne);
    }

    private async Task<IEnumerable<AppAlert>> SoldeNegatifAsync(CancellationToken cancellationToken)
    {
        var stats = await _summaryService.GetDashboardStatsAsync(cancellationToken);
        if (stats.Balance >= SeuilSoldeNegatif)
            return [];

        return
        [
            new AppAlert(
                AlertKind.NegativeBalance,
                "Solde négatif",
                $"Votre solde est de {Duree(stats.Balance)}, sous le seuil de {Duree(SeuilSoldeNegatif)}.",
                null),
        ];
    }

    private async Task<IEnumerable<AppAlert>> ResumeHebdomadaireAsync(
        DateOnly aujourdhui, CancellationToken cancellationToken)
    {
        // Proposé en début de semaine seulement : un bilan de la semaine écoulée n'a
        // d'intérêt qu'une fois celle-ci terminée.
        if (aujourdhui.DayOfWeek is not (DayOfWeek.Monday or DayOfWeek.Tuesday))
            return [];

        var semainePassee = await _summaryService.GetWeeklyBreakdownAsync(
            aujourdhui.AddDays(-7), cancellationToken);

        if (semainePassee.TotalWorked <= TimeSpan.Zero)
            return [];

        var ecart = semainePassee.Overtime - semainePassee.Owed;
        return
        [
            new AppAlert(
                AlertKind.WeeklySummary,
                $"Bilan de la semaine {semainePassee.IsoWeek}",
                $"{Duree(semainePassee.TotalWorked)} travaillées sur {Duree(semainePassee.TotalExpected)} prévues, soit {Duree(ecart)} d'écart.",
                null),
        ];
    }

    private static string Jour(DateOnly date)
        => date.ToDateTime(TimeOnly.MinValue).ToString("dddd d MMMM", French);

    private static string Duree(TimeSpan duree)
    {
        var signe = duree < TimeSpan.Zero ? "−" : "";
        var absolue = duree.Duration();
        return $"{signe}{(int)absolue.TotalHours}h{absolue.Minutes:00}";
    }
}
