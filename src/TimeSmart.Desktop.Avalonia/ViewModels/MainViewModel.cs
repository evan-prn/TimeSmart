using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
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
    private readonly AppPreferencesService _preferencesService;
    private readonly WorkDayExportService _exportService;
    private readonly AlertService _alertService;
    private readonly IDialogService _dialogService;
    private readonly IFileDialogService _fileDialogService;
    private readonly INotificationService _notificationService;
    private readonly ThemeService _themeService;

    [ObservableProperty]
    private int _year;

    [ObservableProperty]
    private int _month;

    [ObservableProperty]
    private string _currentMonthLabel = string.Empty;

    [ObservableProperty]
    private DateOnly? _selectedDate;

    /// <summary>
    /// Hauteur d'une case du calendrier, pilotée par la densité d'affichage.
    /// </summary>
    /// <remarks>
    /// Portée par le ViewModel plutôt que par une ressource de style : la densité vient
    /// de la base, et une ressource ne saurait pas d'où lire sa valeur.
    /// </remarks>
    [ObservableProperty]
    private double _calendarCellHeight = 60;

    // Totaux du mois affiché, pour l'écran Calendrier. Le tableau de bord raisonne en
    // solde courant, cet écran en bilan du mois qu'on est en train de regarder.
    [ObservableProperty] private string _monthWorkedLabel = "—";
    [ObservableProperty] private string _monthExpectedLabel = "—";
    [ObservableProperty] private string _monthDeltaLabel = "—";
    [ObservableProperty] private string _monthDaysLabel = string.Empty;
    [ObservableProperty] private bool _isMonthDeltaPositive = true;

    public ObservableCollection<CalendarDayViewModel> CalendarDays { get; } = new();

    /// <summary>
    /// Signalements affichés en haut du tableau de bord.
    /// </summary>
    /// <remarks>
    /// Recalculés à chaque rafraîchissement : saisir une journée oubliée doit faire
    /// disparaître l'alerte qui la signalait, sans avoir à rouvrir l'application.
    /// </remarks>
    public ObservableCollection<AppAlert> Alerts { get; } = new();

    public bool HasAlerts => Alerts.Count > 0;

    /// <summary>Alertes masquées pour cette session, pour ne pas les réafficher en boucle.</summary>
    private readonly HashSet<AlertKind> _alertesMasquees = [];

    [RelayCommand]
    private void DismissAlert(AppAlert? alert)
    {
        if (alert is null)
            return;

        _alertesMasquees.Add(alert.Kind);
        Alerts.Remove(alert);
        OnPropertyChanged(nameof(HasAlerts));
    }

    [RelayCommand]
    private async Task OpenAlertDayAsync(AppAlert? alert)
    {
        if (alert?.TargetDate is { } date)
            await GoToDateAsync(date);
    }

    public SidebarViewModel Sidebar { get; } = new();
    public DashboardStatsViewModel Stats { get; } = new();
    public BalanceBreakdownViewModel BalanceBreakdown { get; } = new();
    public BalanceTrendViewModel BalanceTrend { get; } = new();
    public SearchViewModel Search { get; }
    public HistoryViewModel History { get; }
    public StatisticsViewModel Statistics { get; }

    // --- Navigation ---

    public bool IsDashboardActive => Sidebar.ActiveNav == "dash";
    public bool IsCalendarActive => Sidebar.ActiveNav == "cal";
    public bool IsHistoryActive => Sidebar.ActiveNav == "hist";
    public bool IsStatisticsActive => Sidebar.ActiveNav == "stats";

    /// <summary>
    /// Le panneau de saisie n'accompagne que les écrans où une journée est sélectionnée.
    /// </summary>
    /// <remarks>
    /// Sur l'historique et les statistiques il n'aurait rien à montrer, et retiendrait
    /// 380 points de large que le contenu utilise mieux.
    /// </remarks>
    public bool IsEntryPanelVisible => IsDashboardActive || IsCalendarActive;
    public DayEntryPanelViewModel DayEntryPanel { get; }

    // Exposes pour que la vue puisse lier le toast et la couche de dialogue.
    public INotificationService Notifications => _notificationService;
    public IDialogService Dialogs => _dialogService;

    public MainViewModel(
        WorkDayService workDayService,
        WorkScheduleService workScheduleService,
        WorkSummaryService workSummaryService,
        UserProfileService userProfileService,
        AppPreferencesService preferencesService,
        WorkDayExportService exportService,
        SearchService searchService,
        WorkStatisticsService statisticsService,
        AlertService alertService,
        IDialogService dialogService,
        IFileDialogService fileDialogService,
        INotificationService notificationService,
        ThemeService themeService)
    {
        _workDayService = workDayService;
        _workScheduleService = workScheduleService;
        _workSummaryService = workSummaryService;
        _userProfileService = userProfileService;
        _preferencesService = preferencesService;
        _exportService = exportService;
        _alertService = alertService;
        _dialogService = dialogService;
        _fileDialogService = fileDialogService;
        _notificationService = notificationService;
        _themeService = themeService;

        var today = DateTime.Today;
        _year = today.Year;
        _month = today.Month;

        DayEntryPanel = new DayEntryPanelViewModel(workDayService, notificationService);
        DayEntryPanel.DaySaved += async (_, _) => await RefreshAllAsync();

        // Changer de période ne recharge que le graphe : rien d'autre à l'écran ne
        // dépend de cette sélection.
        BalanceTrend.RangeChanged += async (_, _) => await RefreshTrendAsync();

        Search = new SearchViewModel(searchService);
        Search.DateSelected += async (_, date) => await GoToDateAsync(date);

        History = new HistoryViewModel(exportService);
        Statistics = new StatisticsViewModel(statisticsService);

        // Les écrans chargent leurs données à la demande : ni l'historique complet ni
        // les statistiques n'ont à être calculés tant qu'on reste sur le tableau de bord.
        Sidebar.PropertyChanged += async (_, args) =>
        {
            if (args.PropertyName != nameof(SidebarViewModel.ActiveNav))
                return;

            OnPropertyChanged(nameof(IsDashboardActive));
            OnPropertyChanged(nameof(IsCalendarActive));
            OnPropertyChanged(nameof(IsHistoryActive));
            OnPropertyChanged(nameof(IsStatisticsActive));
            OnPropertyChanged(nameof(IsEntryPanelVisible));

            if (IsHistoryActive)
                await History.LoadAsync();
            else if (IsStatisticsActive)
                await Statistics.LoadAsync();
        };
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
        var preferences = await _preferencesService.GetAsync();
        var stats = await _workSummaryService.GetDashboardStatsAsync();

        var dialogViewModel = new SettingsViewModel(
            _workScheduleService, _userProfileService, _preferencesService, _exportService,
            _dialogService, _fileDialogService, _notificationService, _themeService,
            schedule, profile, preferences, stats);

        var view = new SettingsView { DataContext = dialogViewModel };
        var saved = await _dialogService.ShowAsync(view);
        if (saved)
            await RefreshAllAsync();
    }

    private async Task RefreshAllAsync()
    {
        // Les préférences d'affichage sont appliquées en tête : tout ce qui suit produit
        // des libellés déjà mis en forme, il serait trop tard de changer le format après.
        var preferences = await _preferencesService.GetAsync();
        DurationFormatter.CurrentFormat = preferences.DurationFormat;
        CalendarCellHeight = preferences.Density == DisplayDensity.Compact ? 46 : 60;
        DayEntryPanel.ApplyPreferences(preferences.DefaultBreakDuration);

        var frenchCulture = CultureInfo.GetCultureInfo("fr-FR");
        var monthLabel = new DateOnly(Year, Month, 1).ToDateTime(TimeOnly.MinValue).ToString("MMMM yyyy", frenchCulture);
        // La maquette affiche "Août 2026" : le francais ne capitalise pas les mois, la maquette si.
        CurrentMonthLabel = char.ToUpperInvariant(monthLabel[0]) + monthLabel[1..];

        var entries = await _workDayService.GetMonthAsync(Year, Month);
        var today = DateOnly.FromDateTime(DateTime.Today);

        CalendarDays.Clear();

        var firstDay = new DateOnly(Year, Month, 1);
        // Semaine commençant le lundi : DayOfWeek.Monday = 1, ..., Sunday = 0.
        var leadingBlanks = ((int)firstDay.DayOfWeek + 6) % 7;
        var previousMonth = firstDay.AddMonths(-1);
        var daysInPreviousMonth = DateTime.DaysInMonth(previousMonth.Year, previousMonth.Month);
        for (var i = 0; i < leadingBlanks; i++)
            CalendarDays.Add(new CalendarDayViewModel(null, false, daysInPreviousMonth - leadingBlanks + 1 + i));

        foreach (var entry in entries)
            CalendarDays.Add(new CalendarDayViewModel(entry, entry.Date == today));

        // La maquette dessine toujours six semaines pleines : la hauteur du calendrier
        // ne doit pas sauter d'un mois a l'autre.
        var nextMonthDayNumber = 1;
        while (CalendarDays.Count < 42)
            CalendarDays.Add(new CalendarDayViewModel(null, false, nextMonthDayNumber++));

        if (SelectedDate is { } selected)
        {
            var cell = CalendarDays.FirstOrDefault(d => !d.IsPlaceholder && d.Date == selected);
            if (cell is not null)
                cell.IsSelected = true;
        }

        ComputeMonthTotals(entries);

        var schedule = await _workScheduleService.GetAsync();
        var profile = await _userProfileService.GetAsync();
        var stats = await _workSummaryService.GetDashboardStatsAsync();
        var weekBreakdown = await _workSummaryService.GetWeeklyBreakdownAsync(today);
        var evolution = await _workSummaryService.GetBalanceTrendAsync(BalanceTrend.Range);

        var typicalDayDuration = ComputeTypicalDayDuration(schedule);

        await RefreshAlertsAsync();

        Stats.Update(stats, typicalDayDuration);
        BalanceBreakdown.Update(stats);
        BalanceTrend.Update(evolution);
        Sidebar.UpdateWeekProgress(weekBreakdown);
        Sidebar.UpdateProfile(profile, schedule.TotalWeeklyDuration);
    }

    private void ComputeMonthTotals(IReadOnlyList<WorkDayCalendarEntry> entries)
    {
        var saisies = entries.Where(e => e.WorkDayId is not null).ToArray();

        var travaille = saisies.Aggregate(TimeSpan.Zero, (total, e) => total + (e.WorkedDuration ?? TimeSpan.Zero));
        // Le temps prévu ne compte que les journées saisies : additionner tout le mois
        // afficherait un déficit énorme dès le premier jour, alors que rien ne manque.
        var prevu = saisies.Aggregate(TimeSpan.Zero, (total, e) => total + e.ExpectedDuration);
        var ecart = travaille - prevu;

        MonthWorkedLabel = DurationFormatter.Format(travaille);
        MonthExpectedLabel = DurationFormatter.Format(prevu);
        MonthDeltaLabel = DurationFormatter.FormatSigned(ecart);
        IsMonthDeltaPositive = ecart >= TimeSpan.Zero;
        MonthDaysLabel = saisies.Length switch
        {
            0 => "Aucune journée saisie ce mois",
            1 => "1 journée saisie",
            _ => $"{saisies.Length} journées saisies",
        };
    }

    /// <summary>Affiche une journée, en changeant de mois si elle n'est pas à l'écran.</summary>
    private async Task GoToDateAsync(DateOnly date)
    {
        if (date.Year != Year || date.Month != Month)
        {
            Year = date.Year;
            Month = date.Month;
            await RefreshAllAsync();
        }

        await DayClickedAsync(date);
    }

    private async Task RefreshAlertsAsync()
    {
        var alertes = await _alertService.GetAlertsAsync();

        Alerts.Clear();
        foreach (var alerte in alertes.Where(a => !_alertesMasquees.Contains(a.Kind)))
            Alerts.Add(alerte);

        OnPropertyChanged(nameof(HasAlerts));
    }

    private async Task RefreshTrendAsync()
    {
        var evolution = await _workSummaryService.GetBalanceTrendAsync(BalanceTrend.Range);
        BalanceTrend.Update(evolution);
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
