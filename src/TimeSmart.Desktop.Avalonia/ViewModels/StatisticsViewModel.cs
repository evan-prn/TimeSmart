using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using TimeSmart.Application;

namespace TimeSmart.Desktop.ViewModels;

/// <summary>Une barre horizontale de la répartition par jour de semaine.</summary>
public sealed class WeekdayBarViewModel
{
    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    public string Label { get; }
    public string ValueLabel { get; }
    public string CountLabel { get; }
    public double Percent { get; }
    public bool HasData { get; }

    public WeekdayBarViewModel(WeekdayAverage moyenne, TimeSpan maximum)
    {
        var nom = French.DateTimeFormat.GetDayName(moyenne.DayOfWeek);
        Label = char.ToUpperInvariant(nom[0]) + nom[1..];

        HasData = moyenne.DayCount > 0;
        ValueLabel = HasData ? DurationFormatter.Format(moyenne.Average) : "—";
        CountLabel = moyenne.DayCount switch
        {
            0 => "aucune journée",
            1 => "1 journée",
            _ => $"{moyenne.DayCount} journées",
        };

        Percent = maximum > TimeSpan.Zero
            ? moyenne.Average.TotalMinutes / maximum.TotalMinutes * 100
            : 0;
    }
}

/// <summary>Une colonne du total mensuel.</summary>
public sealed class MonthBarViewModel
{
    private const double HauteurMaximale = 110;

    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    public string Label { get; }
    public string ValueLabel { get; }
    public double Height { get; }
    public bool IsCurrentMonth { get; }

    public MonthBarViewModel(MonthlyTotal total, TimeSpan maximum, bool isCurrentMonth)
    {
        Label = total.Month.ToDateTime(TimeOnly.MinValue).ToString("MMM", French).TrimEnd('.');
        ValueLabel = total.DayCount > 0 ? DurationFormatter.Format(total.Worked) : "—";
        IsCurrentMonth = isCurrentMonth;

        Height = maximum > TimeSpan.Zero && total.Worked > TimeSpan.Zero
            ? Math.Max(3, total.Worked.TotalMinutes / maximum.TotalMinutes * HauteurMaximale)
            : 0;
    }
}

/// <summary>
/// Statistiques : comment les journées se déroulent, plutôt que où en est le solde.
/// </summary>
/// <remarks>
/// Écran absent de la maquette. Il répond à des questions que le tableau de bord ne
/// traite pas : quelle est ma journée type, quel jour de la semaine est le plus chargé,
/// comment les mois se comparent entre eux.
/// </remarks>
public sealed partial class StatisticsViewModel : ObservableObject
{
    private readonly WorkStatisticsService _statisticsService;

    public ObservableCollection<WeekdayBarViewModel> Weekdays { get; } = new();
    public ObservableCollection<MonthBarViewModel> Months { get; } = new();

    [ObservableProperty] private string _totalWorkedLabel = "—";
    [ObservableProperty] private string _averageDayLabel = "—";
    [ObservableProperty] private string _averageWeekLabel = "—";
    [ObservableProperty] private string _longestDayLabel = "—";
    [ObservableProperty] private string _longestDayCaption = string.Empty;
    [ObservableProperty] private string _recordedDaysCaption = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasData))]
    private bool _isEmpty = true;

    public bool HasData => !IsEmpty;

    public StatisticsViewModel(WorkStatisticsService statisticsService)
    {
        _statisticsService = statisticsService;
    }

    public async Task LoadAsync()
    {
        var stats = await _statisticsService.GetAsync();
        IsEmpty = stats.RecordedDayCount == 0;

        TotalWorkedLabel = DurationFormatter.Format(stats.TotalWorked);
        AverageDayLabel = DurationFormatter.Format(stats.AverageDayLength);
        AverageWeekLabel = DurationFormatter.Format(stats.AverageWeek);
        LongestDayLabel = DurationFormatter.Format(stats.LongestDay);

        RecordedDaysCaption = stats.RecordedDayCount switch
        {
            0 => "Aucune journée saisie",
            1 => "Sur 1 journée saisie",
            _ => $"Sur {stats.RecordedDayCount} journées saisies",
        };

        LongestDayCaption = stats.LongestDayDate is { } date
            ? date.ToDateTime(TimeOnly.MinValue).ToString("d MMMM yyyy", CultureInfo.GetCultureInfo("fr-FR"))
            : string.Empty;

        // Les deux graphes se lisent en proportion l'un de l'autre : chacun est mis à
        // l'échelle de son propre maximum, sinon un mois creux écraserait tout le reste.
        var maxJour = stats.WeekdayAverages.Count > 0
            ? stats.WeekdayAverages.Max(w => w.Average)
            : TimeSpan.Zero;
        var maxMois = stats.MonthlyTotals.Count > 0
            ? stats.MonthlyTotals.Max(m => m.Worked)
            : TimeSpan.Zero;

        var moisCourant = DateOnly.FromDateTime(DateTime.Today);

        Weekdays.Clear();
        foreach (var moyenne in stats.WeekdayAverages)
            Weekdays.Add(new WeekdayBarViewModel(moyenne, maxJour));

        Months.Clear();
        foreach (var total in stats.MonthlyTotals)
        {
            var estCourant = total.Month.Year == moisCourant.Year && total.Month.Month == moisCourant.Month;
            Months.Add(new MonthBarViewModel(total, maxMois, estCourant));
        }
    }
}
