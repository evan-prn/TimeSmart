using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TimeSmart.Application;
using TimeSmart.Desktop.Services;
using TimeSmart.Domain;

namespace TimeSmart.Desktop.ViewModels;

public sealed partial class SettingsDialogViewModel : ObservableObject
{
    private readonly WorkScheduleService _scheduleService;
    private readonly UserProfileService _userProfileService;
    private readonly IDialogService _dialogService;

    [ObservableProperty] private string _firstName;
    [ObservableProperty] private string _lastName;

    [ObservableProperty] private string _mondayHours;
    [ObservableProperty] private string _tuesdayHours;
    [ObservableProperty] private string _wednesdayHours;
    [ObservableProperty] private string _thursdayHours;
    [ObservableProperty] private string _fridayHours;
    [ObservableProperty] private string _saturdayHours;
    [ObservableProperty] private string _sundayHours;

    [ObservableProperty]
    private string? _errorMessage;

    public SettingsDialogViewModel(
        WorkScheduleService scheduleService,
        UserProfileService userProfileService,
        IDialogService dialogService,
        WeeklySchedule schedule,
        UserProfile profile)
    {
        _scheduleService = scheduleService;
        _userProfileService = userProfileService;
        _dialogService = dialogService;

        _firstName = profile.FirstName;
        _lastName = profile.LastName;

        _mondayHours = ToHoursText(schedule.Monday);
        _tuesdayHours = ToHoursText(schedule.Tuesday);
        _wednesdayHours = ToHoursText(schedule.Wednesday);
        _thursdayHours = ToHoursText(schedule.Thursday);
        _fridayHours = ToHoursText(schedule.Friday);
        _saturdayHours = ToHoursText(schedule.Saturday);
        _sundayHours = ToHoursText(schedule.Sunday);
    }

    private static string ToHoursText(TimeSpan duration) => duration.TotalHours.ToString("0.##", CultureInfo.InvariantCulture);

    [RelayCommand]
    private async Task SaveAsync()
    {
        ErrorMessage = null;

        if (string.IsNullOrWhiteSpace(FirstName) || string.IsNullOrWhiteSpace(LastName))
        {
            ErrorMessage = "Le prénom et le nom sont requis.";
            return;
        }

        if (!TryParseAll(out var values))
        {
            ErrorMessage = "Chaque jour doit être un nombre d'heures valide (ex. 7 ou 7.5).";
            return;
        }

        try
        {
            await _scheduleService.UpdateAsync(values[0], values[1], values[2], values[3], values[4], values[5], values[6]);
            await _userProfileService.UpdateAsync(FirstName, LastName);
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

    private bool TryParseAll(out TimeSpan[] values)
    {
        values = new TimeSpan[7];
        var texts = new[] { MondayHours, TuesdayHours, WednesdayHours, ThursdayHours, FridayHours, SaturdayHours, SundayHours };

        for (var i = 0; i < texts.Length; i++)
        {
            if (!double.TryParse(texts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out var hours) || hours < 0)
                return false;

            values[i] = TimeSpan.FromHours(hours);
        }

        return true;
    }

    [RelayCommand]
    private void Cancel() => _dialogService.Close(false);
}
