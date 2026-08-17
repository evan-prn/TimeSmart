using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TimeSmart.Application;

namespace TimeSmart.Desktop.ViewModels;

/// <summary>
/// Palette de recherche, ouverte par le bouton Rechercher ou par Ctrl+K.
/// </summary>
/// <remarks>
/// Les résultats sont séparés en deux familles à l'affichage, mais la recherche est
/// unique : on tape ce qu'on a en tête, une date ou un mot, sans choisir d'abord.
/// </remarks>
public sealed partial class SearchViewModel : ObservableObject
{
    private readonly SearchService _searchService;

    // Chaque frappe relance une recherche. Les réponses peuvent revenir dans le
    // désordre : on ignore celles qui ne correspondent plus à la dernière requête.
    private int _derniereRequete;

    /// <summary>Levé quand une journée est choisie ; le modèle principal l'ouvre.</summary>
    public event EventHandler<DateOnly>? DateSelected;

    public ObservableCollection<SearchResult> DateResults { get; } = new();
    public ObservableCollection<SearchResult> NoteResults { get; } = new();

    [ObservableProperty]
    private bool _isOpen;

    [ObservableProperty]
    private string _query = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowEmptyState))]
    private bool _hasSearched;

    public bool HasDateResults => DateResults.Count > 0;
    public bool HasNoteResults => NoteResults.Count > 0;

    /// <summary>Vrai quand une recherche a été faite et n'a rien donné.</summary>
    public bool ShowEmptyState => HasSearched && DateResults.Count == 0 && NoteResults.Count == 0;

    public SearchViewModel(SearchService searchService)
    {
        _searchService = searchService;
    }

    [RelayCommand]
    private void Open()
    {
        Query = string.Empty;
        HasSearched = false;
        DateResults.Clear();
        NoteResults.Clear();
        NotifierResultats();
        IsOpen = true;
    }

    [RelayCommand]
    private void Close() => IsOpen = false;

    [RelayCommand]
    private void Select(SearchResult? result)
    {
        if (result is null)
            return;

        IsOpen = false;
        DateSelected?.Invoke(this, result.Date);
    }

    /// <summary>Ouvre le premier résultat, pour la touche Entrée.</summary>
    [RelayCommand]
    private void SelectFirst()
        => Select(DateResults.FirstOrDefault() ?? NoteResults.FirstOrDefault());

    partial void OnQueryChanged(string value) => _ = RechercherAsync(value);

    private async Task RechercherAsync(string requete)
    {
        var numero = ++_derniereRequete;
        var resultats = await _searchService.SearchAsync(requete);

        if (numero != _derniereRequete)
            return;

        DateResults.Clear();
        NoteResults.Clear();

        foreach (var resultat in resultats)
        {
            if (resultat.Kind == SearchResultKind.Date)
                DateResults.Add(resultat);
            else
                NoteResults.Add(resultat);
        }

        HasSearched = !string.IsNullOrWhiteSpace(requete);
        NotifierResultats();
    }

    private void NotifierResultats()
    {
        OnPropertyChanged(nameof(HasDateResults));
        OnPropertyChanged(nameof(HasNoteResults));
        OnPropertyChanged(nameof(ShowEmptyState));
    }
}
