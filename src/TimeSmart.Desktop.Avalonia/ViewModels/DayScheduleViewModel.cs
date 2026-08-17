using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace TimeSmart.Desktop.ViewModels;

/// <summary>
/// Une ligne de l'onglet Horaires : un jour de la semaine et sa durée prévue.
/// </summary>
/// <remarks>
/// La maquette propose une seule valeur d'heures appliquée aux jours cochés. Le modèle
/// existant (<see cref="Domain.WeeklySchedule"/>) sait faire mieux : une durée par jour.
/// On garde cette finesse plutôt que de l'abandonner pour coller au dessin, et on
/// réutilise le composant d'incrément de la maquette sur chaque jour.
/// </remarks>
public sealed partial class DayScheduleViewModel : ObservableObject
{
    // Pas d'incrément de la maquette : un quart d'heure.
    private const double PasHeures = 0.25;
    private const double MaximumHeures = 14;

    public string DayLabel { get; }
    public DayOfWeek DayOfWeek { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DurationLabel))]
    [NotifyPropertyChangedFor(nameof(IsWorked))]
    private double _hours;

    public DayScheduleViewModel(DayOfWeek dayOfWeek, string dayLabel, TimeSpan duration)
    {
        DayOfWeek = dayOfWeek;
        DayLabel = dayLabel;
        _hours = duration.TotalHours;
    }

    public TimeSpan Duration => TimeSpan.FromHours(Hours);

    public bool IsWorked => Hours > 0;

    public string DurationLabel => Hours <= 0
        ? "repos"
        : DurationFormatter.Format(Duration);

    [RelayCommand]
    private void Increase() => Hours = Math.Min(MaximumHeures, Arrondir(Hours + PasHeures));

    [RelayCommand]
    private void Decrease() => Hours = Math.Max(0, Arrondir(Hours - PasHeures));

    // Les additions successives de 0,25 accumulent une erreur en virgule flottante :
    // on recale sur le pas à chaque fois.
    private static double Arrondir(double heures) =>
        Math.Round(heures / PasHeures, MidpointRounding.AwayFromZero) * PasHeures;

    public string ToHoursText() => Hours.ToString("0.##", CultureInfo.InvariantCulture);
}
