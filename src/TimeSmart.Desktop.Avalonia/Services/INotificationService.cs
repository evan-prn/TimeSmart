using System.ComponentModel;

namespace TimeSmart.Desktop.Services;

/// <summary>
/// Notification transitoire affichee en bas de fenetre.
/// </summary>
/// <remarks>
/// La maquette definit un toast precis (fond sombre, pastille verte, disparition
/// apres 3 secondes). On expose donc l'etat plutot qu'une file de messages : la vue
/// s'y lie directement et garde la main sur le rendu.
/// </remarks>
public interface INotificationService : INotifyPropertyChanged
{
    string? CurrentMessage { get; }

    bool IsVisible { get; }

    void Show(string message);
}
