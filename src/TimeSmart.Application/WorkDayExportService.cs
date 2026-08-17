using TimeSmart.Domain;

namespace TimeSmart.Application;

/// <summary>
/// Prépare les données d'export et gère la remise à zéro de l'historique.
/// </summary>
/// <remarks>
/// Ce service ne produit ni fichier ni format : il ne sait que rassembler et calculer.
/// L'écriture CSV ou PDF appartient à la couche de présentation, qui seule connaît le
/// système de fichiers et les boîtes de dialogue.
/// </remarks>
public sealed class WorkDayExportService
{
    private readonly IWorkDayRepository _workDayRepository;
    private readonly IWeeklyScheduleRepository _scheduleRepository;

    public WorkDayExportService(
        IWorkDayRepository workDayRepository,
        IWeeklyScheduleRepository scheduleRepository)
    {
        _workDayRepository = workDayRepository;
        _scheduleRepository = scheduleRepository;
    }

    /// <summary>Toutes les journées saisies, de la plus ancienne à la plus récente.</summary>
    public async Task<IReadOnlyList<WorkDayExportRow>> GetAllRowsAsync(CancellationToken cancellationToken = default)
    {
        var days = await _workDayRepository.GetAllAsync(cancellationToken);
        return await ToRowsAsync(days, cancellationToken);
    }

    /// <summary>Les journées d'un mois donné.</summary>
    public async Task<IReadOnlyList<WorkDayExportRow>> GetMonthRowsAsync(
        int year, int month, CancellationToken cancellationToken = default)
    {
        var start = new DateOnly(year, month, 1);
        var days = await _workDayRepository.GetByDateRangeAsync(
            start, start.AddMonths(1).AddDays(-1), cancellationToken);
        return await ToRowsAsync(days, cancellationToken);
    }

    private async Task<IReadOnlyList<WorkDayExportRow>> ToRowsAsync(
        IReadOnlyList<WorkDay> days, CancellationToken cancellationToken)
    {
        var schedule = await _scheduleRepository.GetAsync(cancellationToken);

        return days
            .OrderBy(d => d.Date)
            .Select(day =>
            {
                var expected = schedule.GetExpectedDuration(day.Date.DayOfWeek);
                return new WorkDayExportRow(
                    day.Date,
                    day.StartTime,
                    day.EndTime,
                    day.BreakDuration,
                    day.WorkedDuration,
                    expected,
                    day.WorkedDuration - expected,
                    WorkDayStatusCalculator.Compute(expected, day),
                    day.Note);
            })
            .ToArray();
    }

    /// <summary>Mois pour lesquels au moins une journée est saisie, du plus récent au plus ancien.</summary>
    public async Task<IReadOnlyList<DateOnly>> GetMonthsWithEntriesAsync(CancellationToken cancellationToken = default)
    {
        var days = await _workDayRepository.GetAllAsync(cancellationToken);
        return days
            .Select(d => new DateOnly(d.Date.Year, d.Date.Month, 1))
            .Distinct()
            .OrderByDescending(d => d)
            .ToArray();
    }

    /// <summary>
    /// Supprime définitivement toutes les journées saisies.
    /// </summary>
    /// <remarks>
    /// Ne touche ni au profil, ni au contrat, ni aux préférences : la maquette parle de
    /// réinitialiser l'historique et le solde, pas de réinstaller l'application.
    /// </remarks>
    public Task<int> DeleteAllWorkDaysAsync(CancellationToken cancellationToken = default)
        => _workDayRepository.DeleteAllAsync(cancellationToken);
}
