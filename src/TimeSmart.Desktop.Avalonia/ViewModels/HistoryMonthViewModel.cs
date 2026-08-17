using System.Globalization;
using TimeSmart.Application;
using TimeSmart.Domain;

namespace TimeSmart.Desktop.ViewModels;

/// <summary>Une journée dans la liste de l'historique.</summary>
public sealed class HistoryRowViewModel
{
    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    public string DayLabel { get; }
    public string WeekdayLabel { get; }
    public string HoursLabel { get; }
    public string BreakLabel { get; }
    public string WorkedLabel { get; }
    public string DeltaLabel { get; }
    public string? Note { get; }
    public bool HasNote { get; }

    public bool IsOvertime { get; }
    public bool IsDeficit { get; }

    public HistoryRowViewModel(WorkDayExportRow row)
    {
        DayLabel = row.Date.Day.ToString("00", CultureInfo.InvariantCulture);
        WeekdayLabel = French.DateTimeFormat.GetAbbreviatedDayName(row.Date.DayOfWeek).TrimEnd('.');
        HoursLabel = $"{row.StartTime:HH\\:mm} – {row.EndTime:HH\\:mm}";
        BreakLabel = DurationFormatter.Format(row.BreakDuration);
        WorkedLabel = DurationFormatter.Format(row.WorkedDuration);
        DeltaLabel = DurationFormatter.FormatSigned(row.Delta);
        Note = row.Note;
        HasNote = !string.IsNullOrWhiteSpace(row.Note);

        IsOvertime = row.Status == WorkDayStatus.Overtime;
        IsDeficit = row.Status == WorkDayStatus.Deficit;
    }
}

/// <summary>Un mois de l'historique, avec son total et ses journées.</summary>
public sealed class HistoryMonthViewModel
{
    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    public string MonthLabel { get; }
    public string SummaryLabel { get; }
    public string DeltaLabel { get; }
    public bool IsDeltaPositive { get; }
    public IReadOnlyList<HistoryRowViewModel> Rows { get; }

    public HistoryMonthViewModel(DateOnly month, IReadOnlyList<WorkDayExportRow> rows)
    {
        var libelle = month.ToDateTime(TimeOnly.MinValue).ToString("MMMM yyyy", French);
        MonthLabel = char.ToUpperInvariant(libelle[0]) + libelle[1..];

        var travaille = rows.Aggregate(TimeSpan.Zero, (total, r) => total + r.WorkedDuration);
        var ecart = rows.Aggregate(TimeSpan.Zero, (total, r) => total + r.Delta);

        SummaryLabel = $"{rows.Count} journée{(rows.Count > 1 ? "s" : "")} · {DurationFormatter.Format(travaille)}";
        DeltaLabel = DurationFormatter.FormatSigned(ecart);
        IsDeltaPositive = ecart >= TimeSpan.Zero;

        Rows = rows.OrderByDescending(r => r.Date).Select(r => new HistoryRowViewModel(r)).ToArray();
    }
}
