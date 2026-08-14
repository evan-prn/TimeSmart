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

    // Jour du mois précédent/suivant affiché en atténué (mockup), distinct d'une case vide.
    public bool IsOutOfMonth => Entry is null && _outOfMonthDayNumber is not null;
    public bool IsPlaceholder => Entry is null && _outOfMonthDayNumber is null;
    public bool IsClickable => Entry is not null;
    public DateOnly Date => Entry?.Date ?? default;
    public int DayNumber => Entry?.Date.Day ?? _outOfMonthDayNumber ?? 0;
    public WorkDayStatus Status => Entry?.Status ?? WorkDayStatus.Pending;
    public bool IsPendingToday => IsToday && Status == WorkDayStatus.Pending;

    public string HoursLabel => Entry?.WorkedDuration is { } worked
        ? $"{DurationFormatter.Format(worked)} / {DurationFormatter.Format(Entry.ExpectedDuration)}"
        : string.Empty;
}
