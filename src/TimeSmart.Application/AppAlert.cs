namespace TimeSmart.Application;

public enum AlertKind
{
    /// <summary>La journée du jour est travaillée et n'est pas encore saisie.</summary>
    TodayNotEntered = 0,

    /// <summary>Des journées travaillées passées sont restées sans saisie.</summary>
    ForgottenDays = 1,

    /// <summary>Le solde est passé sous le seuil d'alerte.</summary>
    NegativeBalance = 2,

    /// <summary>Bilan de la semaine écoulée, proposé en début de semaine.</summary>
    WeeklySummary = 3,
}

/// <summary>
/// Un signalement affiché à l'ouverture de l'application.
/// </summary>
/// <remarks>
/// <see cref="TargetDate"/> permet à l'interface de proposer une action utile plutôt
/// qu'un simple message : ouvrir la journée concernée.
/// </remarks>
public sealed record AppAlert(AlertKind Kind, string Title, string Message, DateOnly? TargetDate);
