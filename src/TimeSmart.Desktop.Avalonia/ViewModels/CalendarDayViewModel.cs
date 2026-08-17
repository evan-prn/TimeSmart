using CommunityToolkit.Mvvm.ComponentModel;
using TimeSmart.Application;
using TimeSmart.Domain;

namespace TimeSmart.Desktop.ViewModels;

public sealed partial class CalendarDayViewModel : ObservableObject
{
    public WorkDayCalendarEntry? Entry { get; }
    public bool IsToday { get; }
    private readonly int? _outOfMonthDayNumber;

    [ObservableProperty]
    private bool _isSelected;

    public CalendarDayViewModel(WorkDayCalendarEntry? entry, bool isToday, int? outOfMonthDayNumber = null)
    {
        Entry = entry;
        IsToday = isToday;
        _outOfMonthDayNumber = outOfMonthDayNumber;
    }

    // Jour du mois précédent/suivant affiché en atténué (maquette), distinct d'une case vide.
    public bool IsOutOfMonth => Entry is null && _outOfMonthDayNumber is not null;
    public bool IsPlaceholder => Entry is null && _outOfMonthDayNumber is null;
    public bool IsClickable => Entry is not null;
    public DateOnly Date => Entry?.Date ?? default;
    public int DayNumber => Entry?.Date.Day ?? _outOfMonthDayNumber ?? 0;
    public WorkDayStatus Status => Entry?.Status ?? WorkDayStatus.Pending;
    public bool IsPendingToday => IsToday && Status == WorkDayStatus.Pending;

    /// <summary>Journée à venir : la maquette l'atténue légèrement.</summary>
    public bool IsFuture => Entry is not null && Entry.Date > DateOnly.FromDateTime(DateTime.Today);

    private bool IsWeekend => Entry is not null
        && Entry.Date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;

    private bool HasEntry => Entry?.WorkDayId is not null;

    // Les états ci-dessous pilotent les classes de style de la case, et sont
    // mutuellement exclusifs. L'ordre de priorité reprend celui de la maquette :
    // journée en cours, puis hors mois, puis week-end vide, puis statut réel.
    public bool IsPendingTodayCell => IsPendingToday;
    public bool IsOutOfMonthCell => !IsPendingTodayCell && IsOutOfMonth;
    public bool IsWeekendCell => !IsPendingTodayCell && !IsOutOfMonthCell && IsWeekend && !HasEntry;

    private bool IsStatusCell => !IsPendingTodayCell && !IsOutOfMonthCell && !IsWeekendCell;

    public bool IsOnTargetCell => IsStatusCell && Status == WorkDayStatus.OnTarget;
    public bool IsOvertimeCell => IsStatusCell && Status == WorkDayStatus.Overtime;
    public bool IsDeficitCell => IsStatusCell && Status == WorkDayStatus.Deficit;
    public bool IsEmptyCell => IsStatusCell
        && Status is WorkDayStatus.Pending or WorkDayStatus.RestDay;

    /// <summary>Durée travaillée, ou « en cours » pour la journée du jour non saisie.</summary>
    public string HoursLabel => IsPendingToday
        ? "en cours"
        : Entry?.WorkedDuration is { } worked
            ? DurationFormatter.Format(worked)
            : string.Empty;
}
