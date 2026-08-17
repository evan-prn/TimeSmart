using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using TimeSmart.Desktop.ViewModels;

namespace TimeSmart.Desktop.Views;

public partial class SearchOverlayView : UserControl
{
    public SearchOverlayView()
    {
        InitializeComponent();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        if (DataContext is SearchViewModel modele)
            modele.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(SearchViewModel.IsOpen) && modele.IsOpen)
                    DonnerLeFocusAuChamp();
            };
    }

    /// <summary>
    /// Place le curseur dans le champ dès l'ouverture.
    /// </summary>
    /// <remarks>
    /// Différé d'un tour de boucle : au moment où IsOpen devient vrai, le panneau n'est
    /// pas encore rendu et un contrôle invisible ne peut pas prendre le focus.
    /// </remarks>
    private void DonnerLeFocusAuChamp() =>
        Dispatcher.UIThread.Post(
            () => this.FindControl<TextBox>("ChampRecherche")?.Focus(),
            DispatcherPriority.Background);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (DataContext is SearchViewModel modele && modele.IsOpen)
        {
            switch (e.Key)
            {
                case Key.Escape:
                    modele.CloseCommand.Execute(null);
                    e.Handled = true;
                    return;

                case Key.Enter:
                    modele.SelectFirstCommand.Execute(null);
                    e.Handled = true;
                    return;
            }
        }

        base.OnKeyDown(e);
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
