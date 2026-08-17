namespace TimeSmart.Application;

public enum SearchResultKind
{
    /// <summary>La requête a été comprise comme une date.</summary>
    Date = 0,

    /// <summary>La requête a été trouvée dans la note d'une journée.</summary>
    Note = 1,
}

/// <summary>
/// Une réponse de la recherche : toujours une journée, quelle qu'ait été la question.
/// </summary>
/// <remarks>
/// Chercher par date ou par note revient au même geste : retrouver une journée pour
/// l'ouvrir. Le <see cref="Kind"/> ne sert qu'à regrouper l'affichage, pas à changer
/// ce qui se passe à la sélection.
/// </remarks>
public sealed record SearchResult(DateOnly Date, string Title, string Subtitle, SearchResultKind Kind);
