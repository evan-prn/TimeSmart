using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using TimeSmart.Application;

namespace TimeSmart.Desktop.ViewModels;

public sealed partial class DashboardStatsViewModel : ObservableObject
{
    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    [ObservableProperty] private string _totalWorkedLabel = "0h00";
    [ObservableProperty] private string _totalWorkedCaption = string.Empty;

    [ObservableProperty] private string _overtimeLabel = "0h00";
    [ObservableProperty] private string _overtimeCaption = string.Empty;

    [ObservableProperty] private string _owedLabel = "0h00";
    [ObservableProperty] private string _owedCaption = string.Empty;

    [ObservableProperty] private string _balanceLabel = "0h00";
    [ObservableProperty] private string _balanceCaption = string.Empty;
    [ObservableProperty] private string _balanceChipText = string.Empty;
    [ObservableProperty] private bool _isBalanceNonNegative;

    public void Update(DashboardStats stats, TimeSpan typicalDayDuration)
    {
        TotalWorkedLabel = DurationFormatter.FormatWide(stats.TotalWorked);
        TotalWorkedCaption = stats.FirstEntryDate is { } first
            ? $"Depuis le {first.ToDateTime(TimeOnly.MinValue).ToString("d MMMM", French)} · {stats.DaysRecordedCount} jour{Plural(stats.DaysRecordedCount)} saisis"
            : "Aucune journée saisie";

        OvertimeLabel = DurationFormatter.FormatSignedWide(stats.TotalOvertime);
        OvertimeCaption = $"{DurationFormatter.FormatSignedWide(stats.OvertimeDeltaVsLastWeek)} vs semaine dernière";

        OwedLabel = DurationFormatter.FormatSignedWide(-stats.TotalOwed);
        OwedCaption = stats.IncompleteDaysCount > 0
            ? $"Sur {stats.IncompleteDaysCount} journée{Plural(stats.IncompleteDaysCount)} incomplète{Plural(stats.IncompleteDaysCount)}"
            : "Aucune journée incomplète";

        BalanceLabel = DurationFormatter.FormatSignedWide(stats.Balance);
        IsBalanceNonNegative = stats.IsBalanceNonNegative;
        BalanceChipText = stats.IsBalanceNonNegative ? "À jour" : "À rattraper";
        BalanceCaption = ComputeBalanceCaption(stats, typicalDayDuration);
    }

    private static string ComputeBalanceCaption(DashboardStats stats, TimeSpan typicalDayDuration)
    {
        if (stats.Balance < TimeSpan.Zero)
            return "Écart à rattraper progressivement";

        if (typicalDayDuration <= TimeSpan.Zero || stats.Balance <= TimeSpan.Zero)
            return "Solde positif";

        var days = Math.Round(stats.Balance.TotalMinutes / typicalDayDuration.TotalMinutes * 2, MidpointRounding.AwayFromZero) / 2;
        if (days <= 0)
            return "Solde positif";

        var daysLabel = days % 1 == 0 ? days.ToString("0", CultureInfo.InvariantCulture) : days.ToString("0.0", CultureInfo.InvariantCulture);
        return $"Équivaut à {daysLabel} journée{(days > 1 ? "s" : "")} de repos";
    }

    private static string Plural(int count) => count > 1 ? "s" : "";
}
