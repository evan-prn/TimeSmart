using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using TimeSmart.Desktop.ViewModels;

namespace TimeSmart.Desktop.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    public MainWindow(MainViewModel viewModel) : this()
    {
        DataContext = viewModel;
    }

    protected override async void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);

        // Le chargement initial lit la base : il ne peut pas se faire dans le
        // constructeur, qui est appelé par le conteneur avant l'ouverture de la fenêtre.
        if (DataContext is MainViewModel viewModel)
            await viewModel.LoadedCommand.ExecuteAsync(null);
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
