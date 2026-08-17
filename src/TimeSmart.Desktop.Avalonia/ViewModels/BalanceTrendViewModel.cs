using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TimeSmart.Application;

namespace TimeSmart.Desktop.ViewModels;

/// <summary>
/// Graphe d'évolution du solde, sur huit semaines, un trimestre ou un an.
/// </summary>
/// <remarks>
/// L'échelle verticale est recalculée à chaque série. La maquette fige un rapport de
/// 9,2 points par heure, ce qui convient à huit semaines de solde hebdomadaire mais
/// sature immédiatement sur une année, où les écarts mensuels se cumulent. Les
/// graduations suivent l'échelle, sans quoi elles mentiraient sur ce qu'on lit.
/// </remarks>
public sealed partial class BalanceTrendViewModel : ObservableObject
{
    // Plancher d'échelle : en dessous, un solde de quelques minutes produirait un graphe
    // aux barres démesurées pour ce qu'elles représentent.
    private const double EchelleMinimaleHeures = 10;

    /// <summary>Levé quand l'utilisateur change de période ; le modèle principal recharge.</summary>
    public event EventHandler? RangeChanged;

    public ObservableCollection<BalanceTrendBarViewModel> Bars { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEightWeeks))]
    [NotifyPropertyChangedFor(nameof(IsThreeMonths))]
    [NotifyPropertyChangedFor(nameof(IsYear))]
    private BalanceTrendRange _range = BalanceTrendRange.EightWeeks;

    public bool IsEightWeeks
    {
        get => Range == BalanceTrendRange.EightWeeks;
        set { if (value) SelectRange(BalanceTrendRange.EightWeeks); }
    }

    public bool IsThreeMonths
    {
        get => Range == BalanceTrendRange.ThreeMonths;
        set { if (value) SelectRange(BalanceTrendRange.ThreeMonths); }
    }

    public bool IsYear
    {
        get => Range == BalanceTrendRange.Year;
        set { if (value) SelectRange(BalanceTrendRange.Year); }
    }

    private void SelectRange(BalanceTrendRange range)
    {
        if (Range == range)
            return;

        Range = range;
        RangeChanged?.Invoke(this, EventArgs.Empty);
    }

    // --- Graduations, dérivées de l'échelle courante ---

    [ObservableProperty] private string _axisTopLabel = "+10h";
    [ObservableProperty] private string _axisMidLabel = "+5h";
    [ObservableProperty] private string _axisBottomLabel = "−5h";

    public void Update(IReadOnlyList<BalanceTrendPoint> points)
    {
        var echelle = ComputeScale(points);

        AxisTopLabel = $"+{echelle:0}h";
        AxisMidLabel = $"+{echelle / 2:0}h";
        AxisBottomLabel = $"−{echelle / 2:0}h";

        Bars.Clear();
        for (var i = 0; i < points.Count; i++)
            Bars.Add(new BalanceTrendBarViewModel(points[i], echelle, isCurrentPeriod: i == points.Count - 1));
    }

    /// <summary>
    /// Choisit une échelle qui contient toute la série, arrondie à un multiple de cinq.
    /// </summary>
    /// <remarks>
    /// La zone négative ne fait que la moitié de la hauteur de la positive : un solde
    /// négatif compte donc double dans le calcul, faute de quoi il déborderait.
    /// </remarks>
    private static double ComputeScale(IReadOnlyList<BalanceTrendPoint> points)
    {
        if (points.Count == 0)
            return EchelleMinimaleHeures;

        var maximum = points.Max(p => p.Balance > TimeSpan.Zero ? p.Balance.TotalHours : 0);
        var minimum = points.Min(p => p.Balance < TimeSpan.Zero ? p.Balance.TotalHours : 0);

        var necessaire = Math.Max(maximum, -minimum * 2);
        var arrondie = Math.Ceiling(necessaire / 5) * 5;
        return Math.Max(EchelleMinimaleHeures, arrondie);
    }
}
