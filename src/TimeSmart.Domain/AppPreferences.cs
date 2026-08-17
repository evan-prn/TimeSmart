namespace TimeSmart.Domain;

/// <summary>
/// Préférences de l'application, en un seul enregistrement.
/// </summary>
/// <remarks>
/// Regroupe les réglages de la fenêtre Paramètres qui ne relèvent ni du profil
/// (<see cref="UserProfile"/>) ni du contrat de travail (<see cref="WeeklySchedule"/>).
///
/// Les mises à jour sont groupées par onglet plutôt qu'exposées propriété par propriété :
/// une validation ne se raisonne que sur un ensemble cohérent, et cela évite qu'un appelant
/// laisse l'entité dans un état à moitié valide.
/// </remarks>
public sealed class AppPreferences
{
    public const int SingletonId = 1;

    /// <summary>Arrondis proposés par la maquette, en minutes.</summary>
    public static readonly int[] ArrondisAutorises = [1, 5, 15];

    private const int PauseMaximaleMinutes = 240;

    public int Id { get; private set; }

    // --- Profil : compléments sans place dans UserProfile ---
    public string Email { get; private set; } = string.Empty;
    public string JobTitle { get; private set; } = string.Empty;
    public string TimeZoneId { get; private set; } = "Romance Standard Time";

    // --- Règles de saisie ---
    public int RoundingMinutes { get; private set; } = 1;
    public TimeSpan DefaultBreakDuration { get; private set; } = TimeSpan.FromHours(1);
    public bool CarryOverBalanceMonthly { get; private set; } = true;

    // --- Notifications ---
    public bool DailyReminderEnabled { get; private set; } = true;
    public bool WeeklySummaryEnabled { get; private set; }
    public bool NegativeBalanceAlertEnabled { get; private set; } = true;
    public bool ForgottenDayAlertEnabled { get; private set; } = true;

    // --- Apparence ---
    public AppTheme Theme { get; private set; } = AppTheme.Light;
    public AccentColor Accent { get; private set; } = AccentColor.Blue;
    public DisplayDensity Density { get; private set; } = DisplayDensity.Comfortable;
    public DurationDisplayFormat DurationFormat { get; private set; } = DurationDisplayFormat.HoursMinutes;

    // --- Données ---
    public bool AutoBackupEnabled { get; private set; } = true;
    public string ExportDirectory { get; private set; } = string.Empty;

    // Constructeur sans paramètre pour Entity Framework, qui affecte ensuite les
    // propriétés directement. Les dix-sept réglages rendraient une liaison par
    // constructeur illisible.
    private AppPreferences()
    {
    }

    public static AppPreferences CreateDefault(int id) => new() { Id = id };

    public void UpdateProfileDetails(string? email, string? jobTitle, string? timeZoneId)
    {
        Email = (email ?? string.Empty).Trim();
        JobTitle = (jobTitle ?? string.Empty).Trim();

        var fuseau = (timeZoneId ?? string.Empty).Trim();
        TimeZoneId = string.IsNullOrEmpty(fuseau) ? "Romance Standard Time" : fuseau;
    }

    public void UpdateWorkRules(int roundingMinutes, TimeSpan defaultBreakDuration, bool carryOverBalanceMonthly)
    {
        if (!ArrondisAutorises.Contains(roundingMinutes))
            throw new ArgumentOutOfRangeException(
                nameof(roundingMinutes),
                $"L'arrondi doit valoir {string.Join(", ", ArrondisAutorises)} minutes.");

        if (defaultBreakDuration < TimeSpan.Zero || defaultBreakDuration > TimeSpan.FromMinutes(PauseMaximaleMinutes))
            throw new ArgumentOutOfRangeException(
                nameof(defaultBreakDuration),
                $"La pause par défaut doit être comprise entre 0 et {PauseMaximaleMinutes} minutes.");

        RoundingMinutes = roundingMinutes;
        DefaultBreakDuration = defaultBreakDuration;
        CarryOverBalanceMonthly = carryOverBalanceMonthly;
    }

    public void UpdateNotifications(bool dailyReminder, bool weeklySummary, bool negativeBalanceAlert, bool forgottenDayAlert)
    {
        DailyReminderEnabled = dailyReminder;
        WeeklySummaryEnabled = weeklySummary;
        NegativeBalanceAlertEnabled = negativeBalanceAlert;
        ForgottenDayAlertEnabled = forgottenDayAlert;
    }

    public void UpdateAppearance(AppTheme theme, AccentColor accent, DisplayDensity density, DurationDisplayFormat durationFormat)
    {
        Theme = theme;
        Accent = accent;
        Density = density;
        DurationFormat = durationFormat;
    }

    public void UpdateDataSettings(bool autoBackupEnabled, string? exportDirectory)
    {
        AutoBackupEnabled = autoBackupEnabled;
        ExportDirectory = (exportDirectory ?? string.Empty).Trim();
    }

    /// <summary>Arrondit une heure de saisie au pas configuré, au plus proche.</summary>
    public TimeOnly RoundEntryTime(TimeOnly time)
    {
        if (RoundingMinutes <= 1)
            return time;

        var minutesDepuisMinuit = time.Hour * 60 + time.Minute;
        var arrondi = (int)Math.Round(minutesDepuisMinuit / (double)RoundingMinutes, MidpointRounding.AwayFromZero) * RoundingMinutes;

        // Un arrondi vers le haut en fin de journée peut franchir minuit : on reste
        // sur le dernier pas de la journée plutôt que de basculer au lendemain.
        var plafond = 24 * 60 - RoundingMinutes;
        arrondi = Math.Clamp(arrondi, 0, plafond);

        return new TimeOnly(arrondi / 60, arrondi % 60);
    }
}
