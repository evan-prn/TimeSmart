using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TimeSmart.Application;
using TimeSmart.Desktop.Services;
using TimeSmart.Domain;

namespace TimeSmart.Desktop.ViewModels;

public sealed partial class SidebarViewModel : ObservableObject
{
    [ObservableProperty]
    private string _activeNav = "dash";

    [ObservableProperty] private string _weekLabel = string.Empty;
    [ObservableProperty] private string _weekPercentLabel = "0 %";
    [ObservableProperty] private string _weekWorkedLabel = "0h00";
    [ObservableProperty] private string _weekContractedLabel = "/ 0h00";
    [ObservableProperty] private double _weekProgressPercent;
    [ObservableProperty] private string _weekRemainingLabel = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowInitials))]
    private Bitmap? _photo;

    /// <summary>Les initiales ne s'affichent qu'en l'absence de photo.</summary>
    public bool ShowInitials => Photo is null;

    [ObservableProperty] private string _initials = string.Empty;
    [ObservableProperty] private string _firstName = string.Empty;
    [ObservableProperty] private string _fullName = string.Empty;
    [ObservableProperty] private string _contractLabel = string.Empty;

    [RelayCommand]
    private void SetActiveNav(string nav) => ActiveNav = nav;

    public void UpdateWeekProgress(WeeklyBreakdown week)
    {
        WeekLabel = $"Semaine {week.IsoWeek}";

        var percent = week.TotalExpected > TimeSpan.Zero
            ? Math.Clamp(week.TotalWorked.TotalMinutes / week.TotalExpected.TotalMinutes * 100, 0, 100)
            : 0;

        WeekPercentLabel = $"{Math.Round(percent)} %";
        WeekWorkedLabel = DurationFormatter.FormatWide(week.TotalWorked);
        WeekContractedLabel = $"/ {FormatContrat(week.TotalExpected)}";
        WeekProgressPercent = percent;

        var remaining = week.TotalExpected - week.TotalWorked;
        WeekRemainingLabel = remaining > TimeSpan.Zero
            ? $"Il reste {DurationFormatter.FormatWide(remaining)} cette semaine"
            : "Objectif de la semaine atteint";
    }

    /// <summary>
    /// Écrit une durée de contrat, qui est presque toujours un nombre entier d'heures.
    /// </summary>
    /// <remarks>
    /// La maquette affiche « / 35h », sans les minutes : c'est un repère, pas une mesure.
    /// On garde cette écriture, sauf en format décimal où « 35h » jurerait à côté des
    /// « 79,00 » du reste de l'écran.
    /// </remarks>
    private static string FormatContrat(TimeSpan contrat) =>
        DurationFormatter.CurrentFormat == DurationDisplayFormat.Decimal
            ? DurationFormatter.Format(contrat)
            : $"{(int)contrat.TotalHours}h";

    public void UpdateProfile(UserProfile profile, TimeSpan weeklyContract)
    {
        Photo = ProfilePhotoImporter.Charger(profile.PhotoData);
        Initials = profile.Initials;
        FirstName = profile.FirstName;
        FullName = profile.FullName;
        ContractLabel = $"Contrat {FormatContrat(weeklyContract)} / semaine";
    }
}
