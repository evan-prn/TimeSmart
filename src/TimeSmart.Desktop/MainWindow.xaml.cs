using System.Windows;
using TimeSmart.Desktop.ViewModels;
using TimeSmart.Desktop.Views;

namespace TimeSmart.Desktop;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;

        // Le canvas du mockup (1520x970) suppose un écran assez grand. À 125 % d'échelle sur un
        // écran 1080p par exemple, 970px logiques dépassent la zone de travail disponible : la
        // fenêtre s'ouvrirait partiellement hors écran. On la limite à la zone de travail réelle,
        // MinWidth/MinHeight restant le plancher en dessous duquel l'UI ne serait plus utilisable.
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Loaded += async (_, _) =>
        {
            // Construit après Loaded, pas dans le XAML statique : les materialDesign:TimePicker
            // du panneau bloquent l'appli s'ils sont créés pendant InitializeComponent, avant que
            // la boucle de messages du Dispatcher ne tourne.
            DayEntryPanelHost.Content = new DayEntryPanelView { DataContext = viewModel.DayEntryPanel };
            await viewModel.LoadedCommand.ExecuteAsync(null);
        };
    }
}
