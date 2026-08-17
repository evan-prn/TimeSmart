namespace TimeSmart.Application;

/// <summary>
/// Un point du graphe d'évolution : une période et le solde qu'elle a produit.
/// </summary>
/// <remarks>
/// L'étiquette est calculée ici et non dans l'interface, parce qu'elle dépend de la
/// granularité : « S33 » pour une semaine, « août » pour un mois. La vue ne doit pas
/// avoir à deviner ce qu'elle affiche.
/// </remarks>
public sealed record BalanceTrendPoint(string Label, DateOnly PeriodStart, TimeSpan Balance);
