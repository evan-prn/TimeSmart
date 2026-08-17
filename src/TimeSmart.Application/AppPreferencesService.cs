using TimeSmart.Domain;

namespace TimeSmart.Application;

public sealed class AppPreferencesService
{
    private readonly IAppPreferencesRepository _repository;

    public AppPreferencesService(IAppPreferencesRepository repository)
    {
        _repository = repository;
    }

    public Task<AppPreferences> GetAsync(CancellationToken cancellationToken = default)
        => _repository.GetAsync(cancellationToken);

    public async Task UpdateProfileDetailsAsync(
        string? email, string? jobTitle, string? timeZoneId, CancellationToken cancellationToken = default)
    {
        var preferences = await _repository.GetAsync(cancellationToken);
        preferences.UpdateProfileDetails(email, jobTitle, timeZoneId);
        await _repository.SaveAsync(preferences, cancellationToken);
    }

    public async Task UpdateWorkRulesAsync(
        int roundingMinutes, TimeSpan defaultBreakDuration, bool carryOverBalanceMonthly,
        CancellationToken cancellationToken = default)
    {
        var preferences = await _repository.GetAsync(cancellationToken);
        preferences.UpdateWorkRules(roundingMinutes, defaultBreakDuration, carryOverBalanceMonthly);
        await _repository.SaveAsync(preferences, cancellationToken);
    }

    public async Task UpdateNotificationsAsync(
        bool dailyReminder, bool weeklySummary, bool negativeBalanceAlert, bool forgottenDayAlert,
        CancellationToken cancellationToken = default)
    {
        var preferences = await _repository.GetAsync(cancellationToken);
        preferences.UpdateNotifications(dailyReminder, weeklySummary, negativeBalanceAlert, forgottenDayAlert);
        await _repository.SaveAsync(preferences, cancellationToken);
    }

    public async Task UpdateAppearanceAsync(
        AppTheme theme, AccentColor accent, DisplayDensity density, DurationDisplayFormat durationFormat,
        CancellationToken cancellationToken = default)
    {
        var preferences = await _repository.GetAsync(cancellationToken);
        preferences.UpdateAppearance(theme, accent, density, durationFormat);
        await _repository.SaveAsync(preferences, cancellationToken);
    }

    public async Task UpdateDataSettingsAsync(
        bool autoBackupEnabled, string? exportDirectory, CancellationToken cancellationToken = default)
    {
        var preferences = await _repository.GetAsync(cancellationToken);
        preferences.UpdateDataSettings(autoBackupEnabled, exportDirectory);
        await _repository.SaveAsync(preferences, cancellationToken);
    }
}
