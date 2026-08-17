using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;

namespace TimeSmart.Desktop.Services;

public sealed partial class ToastNotificationService : ObservableObject, INotificationService
{
    // Duree de l'animation "tsToast" de la maquette.
    private static readonly TimeSpan Duree = TimeSpan.FromSeconds(3);

    private readonly DispatcherTimer _minuteur;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsVisible))]
    private string? _currentMessage;

    public ToastNotificationService()
    {
        _minuteur = new DispatcherTimer { Interval = Duree };
        _minuteur.Tick += (_, _) =>
        {
            _minuteur.Stop();
            CurrentMessage = null;
        };
    }

    public bool IsVisible => !string.IsNullOrEmpty(CurrentMessage);

    public void Show(string message)
    {
        // Relancer le minuteur sur un message deja affiche evite qu'une notification
        // rapide n'herite du reliquat de temps de la precedente.
        _minuteur.Stop();
        CurrentMessage = message;
        _minuteur.Start();
    }
}
