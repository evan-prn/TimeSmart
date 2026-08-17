using Avalonia;
using TimeSmart.Application;

namespace TimeSmart.Desktop.ViewModels;

public sealed class WeeklyEvolutionBarViewModel
{
    // Echelle de la maquette : 9,2 points de hauteur par heure de solde, zone positive
    // plafonnee a 100 et zone negative a 50. Les deux zones sont asymetriques parce que
    // le graphe reserve deux tiers de sa hauteur au dessus de l'axe.
    private const double PointsParHeure = 9.2;
    private const double HauteurPositiveMax = 100;
    private const double HauteurNegativeMax = 50;

    // Une barre non nulle garde une amorce visible, sinon une semaine a quelques minutes
    // de solde disparaitrait completement.
    private const double HauteurMinimale = 4;

    public string WeekLabel { get; }
    public bool IsCurrentWeek { get; }
    public bool IsPositive { get; }
    public string BalanceLabel { get; }
    public double PositiveBarHeight { get; }
    public double NegativeBarHeight { get; }

    public WeeklyEvolutionBarViewModel(WeekBalancePoint point, bool isCurrentWeek)
    {
        WeekLabel = $"S{point.IsoWeek:00}";
        IsCurrentWeek = isCurrentWeek;
        IsPositive = point.Balance >= TimeSpan.Zero;
        BalanceLabel = DurationFormatter.FormatSigned(point.Balance);

        var heures = point.Balance.TotalHours;
        PositiveBarHeight = heures > 0
            ? Math.Clamp(heures * PointsParHeure, HauteurMinimale, HauteurPositiveMax)
            : 0;
        NegativeBarHeight = heures < 0
            ? Math.Clamp(-heures * PointsParHeure, HauteurMinimale, HauteurNegativeMax)
            : 0;
    }

    /// <summary>Position verticale de l'etiquette de solde, au-dessus ou en dessous de la barre.</summary>
    public Thickness ChipMargin => IsPositive
        ? new Thickness(0, Math.Max(0, HauteurPositiveMax - PositiveBarHeight - 24), 0, 0)
        : new Thickness(0, 76, 0, 0);
}
