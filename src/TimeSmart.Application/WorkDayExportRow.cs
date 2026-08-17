using TimeSmart.Domain;

namespace TimeSmart.Application;

/// <summary>
/// Une journée telle qu'elle part à l'export.
/// </summary>
/// <remarks>
/// Type distinct de <see cref="WorkDayCalendarEntry"/> : l'export doit porter des valeurs
/// figées, y compris l'écart et le statut calculés au moment de l'export, alors que
/// l'entrée de calendrier est une vue vivante que l'interface recompose à chaque
/// changement de barème.
/// </remarks>
public sealed record WorkDayExportRow(
    DateOnly Date,
    TimeOnly StartTime,
    TimeOnly EndTime,
    TimeSpan BreakDuration,
    TimeSpan WorkedDuration,
    TimeSpan ExpectedDuration,
    TimeSpan Delta,
    WorkDayStatus Status,
    string? Note);
