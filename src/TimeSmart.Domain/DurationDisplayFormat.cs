namespace TimeSmart.Domain;

/// <summary>Écriture des durées dans toute l'application.</summary>
public enum DurationDisplayFormat
{
    /// <summary>Heures et minutes séparées : <c>8h30</c>.</summary>
    HoursMinutes = 0,

    /// <summary>Heures décimales : <c>8,50</c>. Attendu par la plupart des logiciels de paie.</summary>
    Decimal = 1,
}
