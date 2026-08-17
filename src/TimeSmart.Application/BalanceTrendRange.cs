namespace TimeSmart.Application;

/// <summary>
/// Période couverte par le graphe d'évolution du solde.
/// </summary>
/// <remarks>
/// La granularité change avec la période, et ce n'est pas un détail d'affichage : une
/// année en semaines ferait 52 barres dans la largeur prévue pour huit, illisibles et
/// sans étiquettes. Au-delà du trimestre, le mois devient l'unité pertinente.
/// </remarks>
public enum BalanceTrendRange
{
    /// <summary>Huit dernières semaines.</summary>
    EightWeeks = 0,

    /// <summary>Treize dernières semaines, soit un trimestre.</summary>
    ThreeMonths = 1,

    /// <summary>Douze derniers mois.</summary>
    Year = 2,
}
