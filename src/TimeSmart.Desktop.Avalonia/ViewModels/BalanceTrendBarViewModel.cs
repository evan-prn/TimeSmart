using Avalonia;
using TimeSmart.Application;

namespace TimeSmart.Desktop.ViewModels;

/// <summary>
/// Une barre du graphe d'évolution du solde.
/// </summary>
/// <remarks>
/// Le graphe réserve deux tiers de sa hauteur au-dessus de l'axe, comme la maquette :
/// 100 points pour le positif, 50 pour le négatif. L'échelle n'est pas figée, elle est
/// calculée sur la série entière par <see cref="BalanceTrendViewModel"/>. Une échelle en
/// dur saturerait dès qu'on regarde une année, où les soldes se cumulent.
/// </remarks>
public sealed class BalanceTrendBarViewModel
{
    public const double HauteurPositive = 100;
    public const double HauteurNegative = 50;

    // Une barre non nulle garde une amorce visible, sinon une période à quelques minutes
    // de solde disparaîtrait complètement.
    private const double HauteurMinimale = 4;

    public string Label { get; }
    public bool IsCurrentPeriod { get; }
    public bool IsPositive { get; }
    public string BalanceLabel { get; }
    public double PositiveBarHeight { get; }
    public double NegativeBarHeight { get; }

    public BalanceTrendBarViewModel(BalanceTrendPoint point, double maxHours, bool isCurrentPeriod)
    {
        Label = point.Label;
        IsCurrentPeriod = isCurrentPeriod;
        IsPositive = point.Balance >= TimeSpan.Zero;
        BalanceLabel = DurationFormatter.FormatSigned(point.Balance);

        var heures = point.Balance.TotalHours;
        PositiveBarHeight = heures > 0
            ? Math.Clamp(heures / maxHours * HauteurPositive, HauteurMinimale, HauteurPositive)
            : 0;
        NegativeBarHeight = heures < 0
            ? Math.Clamp(-heures / (maxHours / 2) * HauteurNegative, HauteurMinimale, HauteurNegative)
            : 0;
    }

    /// <summary>Position verticale de l'étiquette de solde, au-dessus ou en dessous de la barre.</summary>
    public Thickness ChipMargin => IsPositive
        ? new Thickness(0, Math.Max(0, HauteurPositive - PositiveBarHeight - 24), 0, 0)
        : new Thickness(0, HauteurPositive - 24, 0, 0);
}
