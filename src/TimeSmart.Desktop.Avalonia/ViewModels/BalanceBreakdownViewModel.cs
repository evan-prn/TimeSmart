using CommunityToolkit.Mvvm.ComponentModel;
using TimeSmart.Application;

namespace TimeSmart.Desktop.ViewModels;

public sealed partial class BalanceBreakdownViewModel : ObservableObject
{
    [ObservableProperty] private string _balanceLabel = "0h00";
    [ObservableProperty] private string _balanceBadgeText = string.Empty;
    [ObservableProperty] private bool _isPositive;

    [ObservableProperty] private double _normalPercent;
    [ObservableProperty] private double _overtimePercent;
    [ObservableProperty] private double _owedPercent;

    [ObservableProperty] private string _normalLabel = "0h00";
    [ObservableProperty] private string _overtimeLabel = "0h00";
    [ObservableProperty] private string _owedLabel = "0h00";

    public void Update(DashboardStats stats)
    {
        BalanceLabel = DurationFormatter.FormatSignedWide(stats.Balance);
        IsPositive = stats.IsBalanceNonNegative;
        BalanceBadgeText = stats.IsBalanceNonNegative ? "Solde positif" : "Solde négatif";

        var total = (stats.TotalWorked + stats.TotalOwed).TotalMinutes;
        if (total > 0)
        {
            var normalMinutes = Math.Max(0, (stats.TotalWorked - stats.TotalOvertime).TotalMinutes);
            NormalPercent = normalMinutes / total * 100;
            OvertimePercent = stats.TotalOvertime.TotalMinutes / total * 100;
            OwedPercent = stats.TotalOwed.TotalMinutes / total * 100;
        }
        else
        {
            NormalPercent = 0;
            OvertimePercent = 0;
            OwedPercent = 0;
        }

        NormalLabel = DurationFormatter.FormatWide(stats.TotalWorked - stats.TotalOvertime);
        OvertimeLabel = DurationFormatter.FormatSignedWide(stats.TotalOvertime);
        OwedLabel = DurationFormatter.FormatSignedWide(-stats.TotalOwed);
    }
}
