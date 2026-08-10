using System.Windows;
using TimeSmart.Application;
using TimeSmart.Domain;

namespace TimeSmart.Desktop;

public partial class MainWindow : Window
{
    private readonly TimeTrackingService _timeTrackingService;
    private TimeEntry? _runningEntry;

    public MainWindow(TimeTrackingService timeTrackingService)
    {
        InitializeComponent();
        _timeTrackingService = timeTrackingService;
        Loaded += async (_, _) => await RefreshEntriesAsync();
    }

    private async void StartButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(DescriptionTextBox.Text))
            return;

        _runningEntry = await _timeTrackingService.StartAsync(DescriptionTextBox.Text.Trim());
        DescriptionTextBox.Clear();
        await RefreshEntriesAsync();
    }

    private async void StopButton_Click(object sender, RoutedEventArgs e)
    {
        if (_runningEntry is null)
            return;

        await _timeTrackingService.StopAsync(_runningEntry.Id);
        _runningEntry = null;
        await RefreshEntriesAsync();
    }

    private async Task RefreshEntriesAsync()
    {
        EntriesListView.ItemsSource = await _timeTrackingService.GetAllAsync();
    }
}
