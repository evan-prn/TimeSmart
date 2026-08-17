using System.ComponentModel;
using Avalonia.Controls;

namespace TimeSmart.Desktop.Services;

/// <summary>
/// Boite de dialogue modale affichee en surimpression de la fenetre principale.
/// </summary>
/// <remarks>
/// Avalonia n'a pas d'equivalent du DialogHost de MaterialDesign. On reproduit son
/// principe : la vue principale reserve une couche au-dessus de son contenu, et ce
/// service pilote ce qui s'y affiche.
/// </remarks>
public interface IDialogService : INotifyPropertyChanged
{
    Control? Content { get; }

    bool IsOpen { get; }

    Task<bool> ShowAsync(Control content);

    void Close(bool result);
}
