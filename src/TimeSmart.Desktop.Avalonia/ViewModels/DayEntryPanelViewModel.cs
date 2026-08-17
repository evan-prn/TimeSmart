using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TimeSmart.Application;
using TimeSmart.Desktop.Services;
using TimeSmart.Domain;

namespace TimeSmart.Desktop.ViewModels;

public sealed partial class DayEntryPanelViewModel : ObservableObject
{
    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    // Horaire de début proposé pour une journée non saisie, faute de mieux : rien dans
    // le modèle ne dit à quelle heure Evan commence.
    private static readonly TimeOnly DebutPropose = new(9, 0);
    private static readonly TimeOnly DebutPausePropose = new(12, 0);

    private readonly WorkDayService _workDayService;
    private readonly INotificationService _notificationService;
    private WorkDayCalendarEntry? _entry;
    private TimeSpan _defaultBreakDuration = TimeSpan.FromHours(1);

    public event EventHandler? DaySaved;

    [ObservableProperty] private DateOnly _date;
    [ObservableProperty] private string _dateLabel = string.Empty;
    [ObservableProperty] private string _statusText = string.Empty;
    [ObservableProperty] private string _statusNote = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsStatusOnTarget))]
    [NotifyPropertyChangedFor(nameof(IsStatusOvertime))]
    [NotifyPropertyChangedFor(nameof(IsStatusDeficit))]
    [NotifyPropertyChangedFor(nameof(IsStatusPendingToday))]
    private WorkDayStatus _status;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsStatusPendingToday))]
    private bool _isToday;

    // La pastille de statut reprend les couleurs des cases du calendrier : ces
    // booléens pilotent ses classes de style.
    public bool IsStatusOnTarget => Status == WorkDayStatus.OnTarget;
    public bool IsStatusOvertime => Status == WorkDayStatus.Overtime;
    public bool IsStatusDeficit => Status == WorkDayStatus.Deficit;
    public bool IsStatusPendingToday => IsToday && Status == WorkDayStatus.Pending;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanClear))]
    private Guid? _workDayId;

    [ObservableProperty] private DateTime? _startTime;
    [ObservableProperty] private DateTime? _endTime;
    [ObservableProperty] private DateTime? _breakStartTime;
    [ObservableProperty] private DateTime? _breakEndTime;
    [ObservableProperty] private string? _note;

    [ObservableProperty] private string? _errorMessage;

    [ObservableProperty] private string _workedLabel = "—";
    [ObservableProperty] private string _expectedLabel = "—";
    [ObservableProperty] private string _gapLabel = "—";
    [ObservableProperty] private string _gapCaption = "Heures supplémentaires";
    [ObservableProperty] private bool _isGapPositive;
    [ObservableProperty] private double _expectedGaugePercent;
    [ObservableProperty] private double _overtimeGaugePercent;

    public bool CanClear => WorkDayId is not null;

    public DayEntryPanelViewModel(WorkDayService workDayService, INotificationService notificationService)
    {
        _workDayService = workDayService;
        _notificationService = notificationService;
    }

    public Task LoadAsync(WorkDayCalendarEntry entry)
    {
        _entry = entry;
        Date = entry.Date;
        DateLabel = ToDateLabel(entry.Date);
        Status = entry.Status;
        WorkDayId = entry.WorkDayId;
        Note = entry.Note;
        ErrorMessage = null;

        IsToday = entry.Date == DateOnly.FromDateTime(DateTime.Today);
        StatusText = ComputeStatusText(entry.Status, IsToday);
        StatusNote = ComputeStatusNote(entry.WorkDayId is not null, IsToday);

        if (entry.StartTime is { } start && entry.EndTime is { } end)
        {
            StartTime = ToDateTime(start);
            EndTime = ToDateTime(end);
            var (breakStart, breakEnd) = SynthesizeBreak(start, end, entry.BreakDuration ?? TimeSpan.Zero);
            BreakStartTime = ToDateTime(breakStart);
            BreakEndTime = ToDateTime(breakEnd);
        }
        else if (entry.ExpectedDuration > TimeSpan.Zero)
        {
            // Journée travaillée non saisie : on propose des horaires plutôt qu'un
            // formulaire vide. C'est ce qu'annonce déjà l'étiquette « Horaires proposés ».
            ApplyProposedHours(entry.ExpectedDuration);
        }
        else
        {
            StartTime = null;
            EndTime = null;
            BreakStartTime = null;
            BreakEndTime = null;
        }

        RecomputeSummary(entry.ExpectedDuration, entry.WorkedDuration);
        return Task.CompletedTask;
    }

    partial void OnStartTimeChanged(DateTime? value) => RecomputeLive();
    partial void OnEndTimeChanged(DateTime? value) => RecomputeLive();
    partial void OnBreakStartTimeChanged(DateTime? value) => RecomputeLive();
    partial void OnBreakEndTimeChanged(DateTime? value) => RecomputeLive();

    private void RecomputeLive()
    {
        if (_entry is null)
            return;

        RecomputeSummary(_entry.ExpectedDuration, TryComputeWorked());
    }

    /// <summary>Applique la durée de pause choisie dans les réglages.</summary>
    public void ApplyPreferences(TimeSpan defaultBreakDuration)
        => _defaultBreakDuration = defaultBreakDuration;

    /// <summary>
    /// Propose des horaires couvrant exactement la durée attendue du jour.
    /// </summary>
    /// <remarks>
    /// La fin est calculée à partir du début, de la durée prévue et de la pause, et non
    /// figée à une heure en dur : sur un contrat de 6h le jeudi, une fin fixe produirait
    /// une proposition en dépassement dès l'ouverture du panneau.
    /// </remarks>
    private void ApplyProposedHours(TimeSpan expectedDuration)
    {
        var today = DateTime.Today;
        StartTime = today.Add(DebutPropose.ToTimeSpan());
        BreakStartTime = today.Add(DebutPausePropose.ToTimeSpan());
        BreakEndTime = BreakStartTime.Value.Add(_defaultBreakDuration);
        EndTime = StartTime.Value.Add(expectedDuration).Add(_defaultBreakDuration);
    }

    private TimeSpan? TryComputeWorked()
    {
        if (StartTime is null || EndTime is null)
            return null;

        var start = TimeOnly.FromDateTime(StartTime.Value);
        var end = TimeOnly.FromDateTime(EndTime.Value);
        if (end <= start)
            return null;

        var breakDuration = TimeSpan.Zero;
        if (BreakStartTime is not null && BreakEndTime is not null)
        {
            var breakStart = TimeOnly.FromDateTime(BreakStartTime.Value);
            var breakEnd = TimeOnly.FromDateTime(BreakEndTime.Value);
            if (breakEnd > breakStart)
                breakDuration = breakEnd - breakStart;
        }

        var worked = (end - start) - breakDuration;
        return worked < TimeSpan.Zero ? TimeSpan.Zero : worked;
    }

    private void RecomputeSummary(TimeSpan expected, TimeSpan? worked)
    {
        ExpectedLabel = DurationFormatter.Format(expected);
        WorkedLabel = worked is { } w ? DurationFormatter.Format(w) : "—";

        if (worked is null)
        {
            GapLabel = "—";
            GapCaption = "Heures supplémentaires";
            IsGapPositive = false;
            ExpectedGaugePercent = 0;
            OvertimeGaugePercent = 0;
            return;
        }

        var gap = worked.Value - expected;
        GapLabel = DurationFormatter.FormatSignedWide(gap);
        IsGapPositive = gap >= TimeSpan.Zero;
        GapCaption = gap < TimeSpan.Zero ? "Heures à devoir" : "Heures supplémentaires";

        if (expected > TimeSpan.Zero)
        {
            ExpectedGaugePercent = Math.Min(100, worked.Value.TotalMinutes / expected.TotalMinutes * 100);
            OvertimeGaugePercent = gap > TimeSpan.Zero
                ? Math.Min(100 - ExpectedGaugePercent, gap.TotalMinutes / expected.TotalMinutes * 100)
                : 0;
        }
        else
        {
            ExpectedGaugePercent = 0;
            OvertimeGaugePercent = worked.Value > TimeSpan.Zero ? 100 : 0;
        }
    }

    [RelayCommand]
    private void ApplyStandardPreset()
        => ApplyProposedHours(_entry?.ExpectedDuration ?? TimeSpan.FromHours(7));

    [RelayCommand]
    private void ApplyMorningOnlyPreset()
    {
        // Demi-journée : pas de pause, la matinée s'arrête à la moitié du temps prévu.
        var expected = _entry?.ExpectedDuration ?? TimeSpan.FromHours(7);
        var today = DateTime.Today;
        StartTime = today.Add(DebutPropose.ToTimeSpan());
        EndTime = StartTime.Value.Add(expected / 2);
        BreakStartTime = EndTime;
        BreakEndTime = EndTime;
    }

    [RelayCommand]
    private async Task ApplyCopyYesterdayAsync()
    {
        var yesterday = await _workDayService.GetDayAsync(Date.AddDays(-1));
        if (yesterday.StartTime is not { } start || yesterday.EndTime is not { } end)
            return;

        StartTime = ToDateTime(start);
        EndTime = ToDateTime(end);
        var (breakStart, breakEnd) = SynthesizeBreak(start, end, yesterday.BreakDuration ?? TimeSpan.Zero);
        BreakStartTime = ToDateTime(breakStart);
        BreakEndTime = ToDateTime(breakEnd);
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        ErrorMessage = null;

        if (StartTime is null || EndTime is null)
        {
            ErrorMessage = "Renseigne une heure de début et une heure de fin.";
            return;
        }

        var start = TimeOnly.FromDateTime(StartTime.Value);
        var end = TimeOnly.FromDateTime(EndTime.Value);
        var breakDuration = TimeSpan.Zero;
        if (BreakStartTime is not null && BreakEndTime is not null)
        {
            var breakStart = TimeOnly.FromDateTime(BreakStartTime.Value);
            var breakEnd = TimeOnly.FromDateTime(BreakEndTime.Value);
            if (breakEnd > breakStart)
                breakDuration = breakEnd - breakStart;
        }

        try
        {
            await _workDayService.SaveDayAsync(Date, start, end, breakDuration, Note);
            var saved = await _workDayService.GetDayAsync(Date);
            var gap = (saved.WorkedDuration ?? TimeSpan.Zero) - saved.ExpectedDuration;
            _notificationService.Show($"Journée enregistrée · {DurationFormatter.FormatSigned(gap)} sur le solde");
            DaySaved?.Invoke(this, EventArgs.Empty);
        }
        catch (ArgumentOutOfRangeException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    [RelayCommand]
    private async Task ClearAsync()
    {
        if (WorkDayId is not { } id)
            return;

        await _workDayService.DeleteDayAsync(id);
        _notificationService.Show("Journée effacée");
        DaySaved?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private async Task RevertAsync()
    {
        if (_entry is not null)
            await LoadAsync(_entry);
    }

    private static DateTime ToDateTime(TimeOnly time) => DateTime.Today.Add(time.ToTimeSpan());

    private static string ToDateLabel(DateOnly date)
    {
        var label = date.ToDateTime(TimeOnly.MinValue).ToString("dddd d MMMM yyyy", French);
        return char.ToUpperInvariant(label[0]) + label[1..];
    }

    // Seule la durée de pause est persistée (WorkDay.BreakDuration), pas les horaires de pause
    // eux-mêmes. À la relecture d'une saisie existante, on reconstruit des horaires plausibles :
    // la pause à midi si midi tombe dans la plage travaillée, sinon juste après le début. Le
    // ré-enregistrement sans y toucher restitue la même durée, même si les horaires affichés
    // peuvent différer de ceux tapés à l'origine.
    private static (TimeOnly Start, TimeOnly End) SynthesizeBreak(TimeOnly start, TimeOnly end, TimeSpan breakDuration)
    {
        if (breakDuration <= TimeSpan.Zero)
            return (end, end);

        var noon = new TimeOnly(12, 0);
        var breakStart = noon > start && noon < end ? noon : start;
        var breakEnd = breakStart.Add(breakDuration);
        if (breakEnd > end)
            breakEnd = end;

        return (breakStart, breakEnd);
    }

    private static string ComputeStatusNote(bool hasEntry, bool isToday) =>
        hasEntry ? "Enregistrée" : (isToday ? "Horaires proposés" : "À compléter");

    private static string ComputeStatusText(WorkDayStatus status, bool isToday) => status switch
    {
        WorkDayStatus.Pending when isToday => "Journée en cours",
        WorkDayStatus.Pending => "Aucune donnée",
        WorkDayStatus.RestDay => "Jour de repos",
        WorkDayStatus.OnTarget => "Journée complète",
        WorkDayStatus.Overtime => "Heures supplémentaires",
        WorkDayStatus.Deficit => "Heures à devoir",
        _ => string.Empty,
    };
}
