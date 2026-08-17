using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using TimeSmart.Application;

namespace TimeSmart.Desktop.ViewModels;

/// <summary>
/// Historique : toutes les journées saisies, du plus récent au plus ancien.
/// </summary>
/// <remarks>
/// Écran absent de la maquette. Le regroupement par mois n'est pas décoratif : sans
/// lui, une liste de plusieurs centaines de lignes ne dirait rien, alors qu'un total
/// mensuel se compare d'un coup d'œil au suivant.
/// </remarks>
public sealed partial class HistoryViewModel : ObservableObject
{
    private readonly WorkDayExportService _exportService;

    public ObservableCollection<HistoryMonthViewModel> Months { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private bool _isLoaded;

    public bool IsEmpty => IsLoaded && Months.Count == 0;

    public HistoryViewModel(WorkDayExportService exportService)
    {
        _exportService = exportService;
    }

    public async Task LoadAsync()
    {
        var lignes = await _exportService.GetAllRowsAsync();

        Months.Clear();
        foreach (var groupe in lignes
                     .GroupBy(r => new DateOnly(r.Date.Year, r.Date.Month, 1))
                     .OrderByDescending(g => g.Key))
        {
            Months.Add(new HistoryMonthViewModel(groupe.Key, groupe.ToArray()));
        }

        IsLoaded = true;
        OnPropertyChanged(nameof(IsEmpty));
    }
}
