using System.Collections.ObjectModel;
using System.Globalization;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TimeSmart.Application;
using TimeSmart.Desktop.Services;
using TimeSmart.Domain;

namespace TimeSmart.Desktop.ViewModels;

/// <summary>
/// Fenêtre Paramètres : cinq onglets sur un même enregistrement de réglages.
/// </summary>
/// <remarks>
/// Le modèle est volontairement plat plutôt que découpé en cinq sous-modèles : les
/// onglets partagent un seul cycle Annuler/Enregistrer, et un découpage n'aurait fait
/// qu'ajouter un niveau d'indirection dans chaque liaison.
///
/// Thème et accent font exception à ce cycle : ils s'appliquent immédiatement, comme
/// l'annonce le pied de la maquette, sinon on choisirait une apparence sans la voir.
/// Annuler restaure donc explicitement l'apparence d'origine.
/// </remarks>
public sealed partial class SettingsViewModel : ObservableObject
{
    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    private readonly WorkScheduleService _scheduleService;
    private readonly UserProfileService _userProfileService;
    private readonly AppPreferencesService _preferencesService;
    private readonly WorkDayExportService _exportService;
    private readonly IDialogService _dialogService;
    private readonly IFileDialogService _fileDialogService;
    private readonly INotificationService _notificationService;
    private readonly ThemeService _themeService;

    private readonly AppTheme _themeInitial;
    private readonly AccentColor _accentInitial;

    // ---------------------------------------------------------------- Onglets

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsProfileTab))]
    [NotifyPropertyChangedFor(nameof(IsScheduleTab))]
    [NotifyPropertyChangedFor(nameof(IsNotificationsTab))]
    [NotifyPropertyChangedFor(nameof(IsAppearanceTab))]
    [NotifyPropertyChangedFor(nameof(IsDataTab))]
    [NotifyPropertyChangedFor(nameof(TabTitle))]
    [NotifyPropertyChangedFor(nameof(TabSubtitle))]
    [NotifyPropertyChangedFor(nameof(FooterHint))]
    private string _activeTab = "profil";

    public bool IsProfileTab => ActiveTab == "profil";
    public bool IsScheduleTab => ActiveTab == "horaires";
    public bool IsNotificationsTab => ActiveTab == "notifs";
    public bool IsAppearanceTab => ActiveTab == "apparence";
    public bool IsDataTab => ActiveTab == "donnees";

    public string TabTitle => ActiveTab switch
    {
        "horaires" => "Horaires de travail",
        "notifs" => "Notifications",
        "apparence" => "Apparence",
        "donnees" => "Données",
        _ => "Profil",
    };

    public string TabSubtitle => ActiveTab switch
    {
        "horaires" => "Durée prévue pour chaque jour et règles de saisie",
        "notifs" => "Ce dont TimeSmart doit vous avertir",
        "apparence" => "Thème, couleur et densité de l'interface",
        "donnees" => "Export, sauvegarde et réinitialisation",
        _ => "Votre identité dans l'application",
    };

    public string FooterHint => IsScheduleTab
        ? "Modifie le calcul des journées à venir uniquement"
        : "Le thème et la couleur sont appliqués immédiatement";

    [RelayCommand]
    private void SelectTab(string tab) => ActiveTab = tab;

    // ---------------------------------------------------------------- Profil

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Initials))]
    [NotifyPropertyChangedFor(nameof(FullName))]
    private string _firstName;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Initials))]
    [NotifyPropertyChangedFor(nameof(FullName))]
    private string _lastName;

    [ObservableProperty] private string _email;
    [ObservableProperty] private string _jobTitle;

    /// <summary>
    /// Fuseaux proposés. On expose les objets et non leurs identifiants : un
    /// « Romance Standard Time » ne dit rien, là où son libellé système donne
    /// « (UTC+01:00) Bruxelles, Copenhague, Madrid, Paris ».
    /// </summary>
    public IReadOnlyList<TimeZoneInfo> TimeZones { get; } = TimeZoneInfo.GetSystemTimeZones();

    [ObservableProperty] private TimeZoneInfo? _selectedTimeZone;

    public string TimeZoneId => SelectedTimeZone?.Id ?? TimeZoneInfo.Local.Id;

    public string FullName => $"{FirstName} {LastName}".Trim();

    // --- Photo de profil ---

    // Les octets en attente d'enregistrement. Le drapeau distingue « pas touché » de
    // « retirée » : dans les deux cas la valeur est nulle, mais seule la seconde doit
    // effacer la photo existante.
    private byte[]? _photoEnAttente;
    private bool _photoModifiee;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPhoto))]
    [NotifyPropertyChangedFor(nameof(ShowInitials))]
    private Bitmap? _photo;

    public bool HasPhoto => Photo is not null;

    /// <summary>Les initiales ne s'affichent qu'en l'absence de photo.</summary>
    public bool ShowInitials => Photo is null;

    [RelayCommand]
    private async Task ChoosePhotoAsync()
    {
        ErrorMessage = null;

        var chemin = await _fileDialogService.AskOpenFilePathAsync(
            "Choisir une photo de profil", "Images", ProfilePhotoImporter.MotifsAcceptes);
        if (chemin is null)
            return;

        var resultat = ProfilePhotoImporter.Importer(chemin);
        if (resultat.Erreur is not null)
        {
            ErrorMessage = resultat.Erreur;
            return;
        }

        _photoEnAttente = resultat.Data;
        _photoModifiee = true;
        Photo = ProfilePhotoImporter.Charger(resultat.Data);
    }

    [RelayCommand]
    private void RemovePhoto()
    {
        ErrorMessage = null;
        _photoEnAttente = null;
        _photoModifiee = true;
        Photo = null;
    }

    public string Initials
    {
        get
        {
            var initiale = (string s) => string.IsNullOrWhiteSpace(s) ? "" : s.Trim()[..1].ToUpperInvariant();
            var valeur = initiale(FirstName) + initiale(LastName);
            return valeur.Length > 0 ? valeur : "—";
        }
    }

    // -------------------------------------------------------------- Horaires

    public ObservableCollection<DayScheduleViewModel> Days { get; } = new();

    [ObservableProperty] private int _defaultBreakMinutes;
    [ObservableProperty] private bool _carryOverBalance;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsRounding1))]
    [NotifyPropertyChangedFor(nameof(IsRounding5))]
    [NotifyPropertyChangedFor(nameof(IsRounding15))]
    private int _roundingMinutes;

    // Avalonia lie un bouton radio à un booléen : on expose un indicateur par choix
    // plutôt que de comparer une valeur dans le XAML.
    public bool IsRounding1 { get => RoundingMinutes == 1; set { if (value) RoundingMinutes = 1; } }
    public bool IsRounding5 { get => RoundingMinutes == 5; set { if (value) RoundingMinutes = 5; } }
    public bool IsRounding15 { get => RoundingMinutes == 15; set { if (value) RoundingMinutes = 15; } }

    public string WeeklyTotalLabel
    {
        get
        {
            var total = TimeSpan.FromHours(Days.Sum(d => d.Hours));
            var joursTravailles = Days.Count(d => d.IsWorked);
            return $"{DurationFormatter.Format(total)} sur {joursTravailles} jour{(joursTravailles > 1 ? "s" : "")}";
        }
    }

    // --------------------------------------------------------- Notifications

    [ObservableProperty] private bool _dailyReminder;
    [ObservableProperty] private bool _weeklySummary;
    [ObservableProperty] private bool _negativeBalanceAlert;
    [ObservableProperty] private bool _forgottenDayAlert;

    // ------------------------------------------------------------- Apparence

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsThemeLight))]
    [NotifyPropertyChangedFor(nameof(IsThemeDark))]
    [NotifyPropertyChangedFor(nameof(IsThemeSystem))]
    private AppTheme _theme;

    public bool IsThemeLight { get => Theme == AppTheme.Light; set { if (value) Theme = AppTheme.Light; } }
    public bool IsThemeDark { get => Theme == AppTheme.Dark; set { if (value) Theme = AppTheme.Dark; } }
    public bool IsThemeSystem { get => Theme == AppTheme.System; set { if (value) Theme = AppTheme.System; } }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAccentBlue))]
    [NotifyPropertyChangedFor(nameof(IsAccentViolet))]
    [NotifyPropertyChangedFor(nameof(IsAccentTeal))]
    [NotifyPropertyChangedFor(nameof(IsAccentMagenta))]
    [NotifyPropertyChangedFor(nameof(IsAccentGreen))]
    private AccentColor _accent;

    public bool IsAccentBlue { get => Accent == AccentColor.Blue; set { if (value) Accent = AccentColor.Blue; } }
    public bool IsAccentViolet { get => Accent == AccentColor.Violet; set { if (value) Accent = AccentColor.Violet; } }
    public bool IsAccentTeal { get => Accent == AccentColor.Teal; set { if (value) Accent = AccentColor.Teal; } }
    public bool IsAccentMagenta { get => Accent == AccentColor.Magenta; set { if (value) Accent = AccentColor.Magenta; } }
    public bool IsAccentGreen { get => Accent == AccentColor.Green; set { if (value) Accent = AccentColor.Green; } }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDensityComfortable))]
    [NotifyPropertyChangedFor(nameof(IsDensityCompact))]
    private DisplayDensity _density;

    public bool IsDensityComfortable { get => Density == DisplayDensity.Comfortable; set { if (value) Density = DisplayDensity.Comfortable; } }
    public bool IsDensityCompact { get => Density == DisplayDensity.Compact; set { if (value) Density = DisplayDensity.Compact; } }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFormatHoursMinutes))]
    [NotifyPropertyChangedFor(nameof(IsFormatDecimal))]
    private DurationDisplayFormat _durationFormat;

    public bool IsFormatHoursMinutes { get => DurationFormat == DurationDisplayFormat.HoursMinutes; set { if (value) DurationFormat = DurationDisplayFormat.HoursMinutes; } }
    public bool IsFormatDecimal { get => DurationFormat == DurationDisplayFormat.Decimal; set { if (value) DurationFormat = DurationDisplayFormat.Decimal; } }

    partial void OnThemeChanged(AppTheme value) => _themeService.ApplyTheme(value);
    partial void OnAccentChanged(AccentColor value) => _themeService.ApplyAccent(value);

    // ---------------------------------------------------------------- Données

    [ObservableProperty] private bool _autoBackup;
    [ObservableProperty] private string _exportDirectory;

    [ObservableProperty] private string _recordedDaysLabel;

    /// <summary>Mot à saisir pour confirmer la réinitialisation.</summary>
    public const string MotDeConfirmation = "SUPPRIMER";

    [ObservableProperty] private bool _isResetConfirming;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanConfirmReset))]
    private string _resetConfirmationText = string.Empty;

    // Une suppression définitive derrière un simple clic finit toujours par arriver par
    // accident : on exige de recopier un mot, ce qui force à lire ce qu'on fait.
    public bool CanConfirmReset =>
        string.Equals(ResetConfirmationText.Trim(), MotDeConfirmation, StringComparison.Ordinal);

    // ---------------------------------------------------------------- État

    [ObservableProperty] private string? _errorMessage;

    public SettingsViewModel(
        WorkScheduleService scheduleService,
        UserProfileService userProfileService,
        AppPreferencesService preferencesService,
        WorkDayExportService exportService,
        IDialogService dialogService,
        IFileDialogService fileDialogService,
        INotificationService notificationService,
        ThemeService themeService,
        WeeklySchedule schedule,
        UserProfile profile,
        AppPreferences preferences,
        DashboardStats stats)
    {
        _scheduleService = scheduleService;
        _userProfileService = userProfileService;
        _preferencesService = preferencesService;
        _exportService = exportService;
        _dialogService = dialogService;
        _fileDialogService = fileDialogService;
        _notificationService = notificationService;
        _themeService = themeService;

        _firstName = profile.FirstName;
        _lastName = profile.LastName;
        _photo = ProfilePhotoImporter.Charger(profile.PhotoData);
        _email = preferences.Email;
        _jobTitle = preferences.JobTitle;
        // Un fuseau enregistré peut avoir disparu du système (machine changée, mise à
        // jour de Windows) : on retombe sur celui de la machine plutôt que sur rien.
        _selectedTimeZone = TimeZones.FirstOrDefault(z => z.Id == preferences.TimeZoneId)
            ?? TimeZones.FirstOrDefault(z => z.Id == TimeZoneInfo.Local.Id)
            ?? TimeZones.FirstOrDefault();

        foreach (var (jour, libelle, duree) in JoursDeLaSemaine(schedule))
            Days.Add(new DayScheduleViewModel(jour, libelle, duree));
        foreach (var jour in Days)
            jour.PropertyChanged += (_, _) => OnPropertyChanged(nameof(WeeklyTotalLabel));

        _defaultBreakMinutes = (int)preferences.DefaultBreakDuration.TotalMinutes;
        _roundingMinutes = preferences.RoundingMinutes;
        _carryOverBalance = preferences.CarryOverBalanceMonthly;

        _dailyReminder = preferences.DailyReminderEnabled;
        _weeklySummary = preferences.WeeklySummaryEnabled;
        _negativeBalanceAlert = preferences.NegativeBalanceAlertEnabled;
        _forgottenDayAlert = preferences.ForgottenDayAlertEnabled;

        _theme = preferences.Theme;
        _accent = preferences.Accent;
        _density = preferences.Density;
        _durationFormat = preferences.DurationFormat;
        _themeInitial = preferences.Theme;
        _accentInitial = preferences.Accent;

        _autoBackup = preferences.AutoBackupEnabled;
        _exportDirectory = string.IsNullOrEmpty(preferences.ExportDirectory)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "TimeSmart")
            : preferences.ExportDirectory;

        _recordedDaysLabel = stats.FirstEntryDate is { } premiere
            ? $"{stats.DaysRecordedCount} journée{(stats.DaysRecordedCount > 1 ? "s" : "")} enregistrée{(stats.DaysRecordedCount > 1 ? "s" : "")} depuis {premiere.ToDateTime(TimeOnly.MinValue).ToString("MMMM yyyy", French)}"
            : "Aucune journée enregistrée pour l'instant";
    }

    private static IEnumerable<(DayOfWeek, string, TimeSpan)> JoursDeLaSemaine(WeeklySchedule schedule) =>
    [
        (DayOfWeek.Monday, "Lundi", schedule.Monday),
        (DayOfWeek.Tuesday, "Mardi", schedule.Tuesday),
        (DayOfWeek.Wednesday, "Mercredi", schedule.Wednesday),
        (DayOfWeek.Thursday, "Jeudi", schedule.Thursday),
        (DayOfWeek.Friday, "Vendredi", schedule.Friday),
        (DayOfWeek.Saturday, "Samedi", schedule.Saturday),
        (DayOfWeek.Sunday, "Dimanche", schedule.Sunday),
    ];

    [RelayCommand]
    private async Task SaveAsync()
    {
        ErrorMessage = null;

        if (string.IsNullOrWhiteSpace(FirstName) || string.IsNullOrWhiteSpace(LastName))
        {
            ErrorMessage = "Le prénom et le nom sont requis.";
            ActiveTab = "profil";
            return;
        }

        try
        {
            var d = Days.ToArray();
            await _scheduleService.UpdateAsync(
                d[0].Duration, d[1].Duration, d[2].Duration, d[3].Duration,
                d[4].Duration, d[5].Duration, d[6].Duration);

            await _userProfileService.UpdateAsync(FirstName, LastName);
            if (_photoModifiee)
                await _userProfileService.UpdatePhotoAsync(_photoEnAttente);
            await _preferencesService.UpdateProfileDetailsAsync(Email, JobTitle, TimeZoneId);
            await _preferencesService.UpdateWorkRulesAsync(
                RoundingMinutes, TimeSpan.FromMinutes(DefaultBreakMinutes), CarryOverBalance);
            await _preferencesService.UpdateNotificationsAsync(
                DailyReminder, WeeklySummary, NegativeBalanceAlert, ForgottenDayAlert);
            await _preferencesService.UpdateAppearanceAsync(Theme, Accent, Density, DurationFormat);
            await _preferencesService.UpdateDataSettingsAsync(AutoBackup, ExportDirectory);

            _dialogService.Close(true);
        }
        catch (ArgumentOutOfRangeException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (ArgumentException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    [RelayCommand]
    private async Task ExportCsvAsync()
    {
        ErrorMessage = null;

        var lignes = await _exportService.GetAllRowsAsync();
        if (lignes.Count == 0)
        {
            ErrorMessage = "Aucune journée à exporter.";
            return;
        }

        var chemin = await _fileDialogService.AskSaveFilePathAsync(
            $"TimeSmart-{DateTime.Today:yyyy-MM-dd}", "csv", "Fichier CSV", ExportDirectory);
        if (chemin is null)
            return;

        try
        {
            await CsvExportWriter.WriteAsync(chemin, lignes);
            _notificationService.Show($"{lignes.Count} journées exportées en CSV");
        }
        catch (IOException ex)
        {
            ErrorMessage = $"Écriture impossible : {ex.Message}";
        }
        catch (UnauthorizedAccessException)
        {
            ErrorMessage = "Écriture refusée à cet emplacement.";
        }
    }

    [RelayCommand]
    private async Task ExportPdfAsync()
    {
        ErrorMessage = null;

        // On exporte le mois courant s'il contient des saisies, sinon le dernier mois
        // qui en contient : produire un relevé vide n'aurait aucun intérêt.
        var moisAvecSaisies = await _exportService.GetMonthsWithEntriesAsync();
        if (moisAvecSaisies.Count == 0)
        {
            ErrorMessage = "Aucune journée à exporter.";
            return;
        }

        var aujourdhui = DateOnly.FromDateTime(DateTime.Today);
        var moisCourant = new DateOnly(aujourdhui.Year, aujourdhui.Month, 1);
        var mois = moisAvecSaisies.Contains(moisCourant) ? moisCourant : moisAvecSaisies[0];

        var lignes = await _exportService.GetMonthRowsAsync(mois.Year, mois.Month);
        var chemin = await _fileDialogService.AskSaveFilePathAsync(
            $"TimeSmart-{mois:yyyy-MM}", "pdf", "Document PDF", ExportDirectory);
        if (chemin is null)
            return;

        try
        {
            PdfExportWriter.Write(chemin, lignes, mois, $"{FirstName} {LastName}".Trim());
            _notificationService.Show($"Relevé de {mois:MMMM yyyy} exporté en PDF");
        }
        catch (IOException ex)
        {
            ErrorMessage = $"Écriture impossible : {ex.Message}";
        }
        catch (UnauthorizedAccessException)
        {
            ErrorMessage = "Écriture refusée à cet emplacement.";
        }
    }

    [RelayCommand]
    private async Task ChooseExportDirectoryAsync()
    {
        var dossier = await _fileDialogService.AskFolderPathAsync("Dossier d'export", ExportDirectory);
        if (dossier is not null)
            ExportDirectory = dossier;
    }

    [RelayCommand]
    private void StartReset()
    {
        ErrorMessage = null;
        ResetConfirmationText = string.Empty;
        IsResetConfirming = true;
    }

    [RelayCommand]
    private void CancelReset()
    {
        IsResetConfirming = false;
        ResetConfirmationText = string.Empty;
    }

    [RelayCommand]
    private async Task ConfirmResetAsync()
    {
        if (!CanConfirmReset)
            return;

        var supprimees = await _exportService.DeleteAllWorkDaysAsync();
        IsResetConfirming = false;
        ResetConfirmationText = string.Empty;
        RecordedDaysLabel = "Aucune journée enregistrée pour l'instant";
        _notificationService.Show($"{supprimees} journées supprimées");
    }

    [RelayCommand]
    private void Cancel()
    {
        // Thème et accent ont été appliqués à la volée : les rétablir fait partie de
        // l'annulation, sinon fermer sans enregistrer laisserait l'interface changée.
        _themeService.ApplyTheme(_themeInitial);
        _themeService.ApplyAccent(_accentInitial);
        _dialogService.Close(false);
    }
}
