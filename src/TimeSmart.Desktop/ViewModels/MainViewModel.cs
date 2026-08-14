using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MaterialDesignThemes.Wpf;
using TimeSmart.Application;
using TimeSmart.Desktop.Services;
using TimeSmart.Desktop.Views;
using TimeSmart.Domain;

namespace TimeSmart.Desktop.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    private readonly WorkDayService _workDayService;
    private readonly WorkScheduleService _workScheduleService;
    private readonly WorkSummaryService _workSummaryService;
    private readonly UserProfileService _userProfileService;
    private readonly IDialogService _dialogService;
    private readonly INotificationService _notificationService;

    [ObservableProperty]
    private int _year;

    [ObservableProperty]
    private int _month;

    [ObservableProperty]
    private string _currentMonthLabel = string.Empty;

    [ObservableProperty]
    private DateOnly? _selectedDate;

    public ObservableCollection<CalendarDayViewModel> CalendarDays { get; } = new();

    public SidebarViewModel Sidebar { get; } = new();
    public DashboardStatsViewModel Stats { get; } = new();
    public BalanceBreakdownViewModel BalanceBreakdown { get; } = new();
    public WeeklyEvolutionViewModel WeeklyEvolution { get; } = new();
    public DayEntryPanelViewModel DayEntryPanel { get; }

    public SnackbarMessageQueue MessageQueue => _notificationService.MessageQueue;

    public MainViewModel(
        WorkDayService workDayService,
        WorkScheduleService workScheduleService,
        WorkSummaryService workSummaryService,
        UserProfileService userProfileService,
        IDialogService dialogService,
        INotificationService notificationService)
    {
        _workDayService = workDayService;
        _workScheduleService = workScheduleService;
        _workSummaryService = workSummaryService;
        _userProfileService = userProfileService;
        _dialogService = dialogService;
        _notificationService = notificationService;

        var today = DateTime.Today;
        _year = today.Year;
        _month = today.Month;

        DayEntryPanel = new DayEntryPanelViewModel(workDayService, notificationService);
        DayEntryPanel.DaySaved += async (_, _) => await RefreshAllAsync();
    }

    [RelayCommand]
    private async Task LoadedAsync()
    {
        await RefreshAllAsync();
        await DayClickedAsync(DateOnly.FromDateTime(DateTime.Today));
    }

    [RelayCommand]
    private Task PreviousMonthAsync()
    {
        ShiftMonth(-1);
        return RefreshAllAsync();
    }

    [RelayCommand]
    private Task NextMonthAsync()
    {
        ShiftMonth(1);
        return RefreshAllAsync();
    }

    [RelayCommand]
    private async Task SelectTodayAsync()
    {
        var today = DateTime.Today;
        Year = today.Year;
        Month = today.Month;
        await RefreshAllAsync();
        await DayClickedAsync(DateOnly.FromDateTime(today));
    }

    private void ShiftMonth(int delta)
    {
        var shifted = new DateOnly(Year, Month, 1).AddMonths(delta);
        Year = shifted.Year;
        Month = shifted.Month;
    }

    [RelayCommand]
    private async Task DayClickedAsync(DateOnly date)
    {
        var cell = CalendarDays.FirstOrDefault(d => !d.IsPlaceholder && d.Date == date);
        if (cell is null)
            return;

        foreach (var day in CalendarDays)
            day.IsSelected = false;
        cell.IsSelected = true;
        SelectedDate = date;

        await DayEntryPanel.LoadAsync(cell.Entry!);
    }

    [RelayCommand]
    private async Task OpenSettingsAsync()
    {
        var schedule = await _workScheduleService.GetAsync();
        var profile = await _userProfileService.GetAsync();
        var dialogViewModel = new SettingsDialogViewModel(_workScheduleService, _userProfileService, _dialogService, schedule, profile);
        var view = new SettingsDialogView { DataContext = dialogViewModel };
        var saved = await _dialogService.ShowAsync(view);
        if (saved)
            await RefreshAllAsync();
    }

    private async Task RefreshAllAsync()
    {
        var frenchCulture = CultureInfo.GetCultureInfo("fr-FR");
        CurrentMonthLabel = new DateOnly(Year, Month, 1).ToDateTime(TimeOnly.MinValue).ToString("MMMM yyyy", frenchCulture);

        var entries = await _workDayService.GetMonthAsync(Year, Month);
        var today = DateOnly.FromDateTime(DateTime.Today);

        CalendarDays.Clear();

        var firstDay = new DateOnly(Year, Month, 1);
        // Semaine commençant le lundi : DayOfWeek.Monday = 1, ..., Sunday = 0.
        var leadingBlanks = ((int)firstDay.DayOfWeek + 6) % 7;
        var daysInPreviousMonth = DateTime.DaysInMonth(firstDay.AddMonths(-1).Year, firstDay.AddMonths(-1).Month);
        for (var i = 0; i < leadingBlanks; i++)
            CalendarDays.Add(new CalendarDayViewModel(null, false, daysInPreviousMonth - leadingBlanks + 1 + i));

        foreach (var entry in entries)
            CalendarDays.Add(new CalendarDayViewModel(entry, entry.Date == today));

        var nextMonthDayNumber = 1;
        while (CalendarDays.Count % 7 != 0)
            CalendarDays.Add(new CalendarDayViewModel(null, false, nextMonthDayNumber++));

        if (SelectedDate is { } selected)
        {
            var cell = CalendarDays.FirstOrDefault(d => !d.IsPlaceholder && d.Date == selected);
            if (cell is not null)
                cell.IsSelected = true;
        }

        var schedule = await _workScheduleService.GetAsync();
        var profile = await _userProfileService.GetAsync();
        var stats = await _workSummaryService.GetDashboardStatsAsync();
        var weekBreakdown = await _workSummaryService.GetWeeklyBreakdownAsync(today);
        var evolution = await _workSummaryService.GetWeeklyEvolutionAsync();

        var typicalDayDuration = ComputeTypicalDayDuration(schedule);

        Stats.Update(stats, typicalDayDuration);
        BalanceBreakdown.Update(stats);
        WeeklyEvolution.Update(evolution);
        Sidebar.UpdateWeekProgress(weekBreakdown);
        Sidebar.UpdateProfile(profile, schedule.TotalWeeklyDuration);
    }

    private static TimeSpan ComputeTypicalDayDuration(WeeklySchedule schedule)
    {
        var days = new[]
        {
            schedule.Monday, schedule.Tuesday, schedule.Wednesday, schedule.Thursday,
            schedule.Friday, schedule.Saturday, schedule.Sunday
        };
        var nonZero = days.Where(d => d > TimeSpan.Zero).ToArray();
        return nonZero.Length > 0
            ? TimeSpan.FromTicks((long)nonZero.Average(d => d.Ticks))
            : TimeSpan.FromHours(7);
    }
}
