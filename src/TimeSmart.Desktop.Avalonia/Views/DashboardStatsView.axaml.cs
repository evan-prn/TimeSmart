using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace TimeSmart.Desktop.Views;

public partial class DashboardStatsView : UserControl
{
    public DashboardStatsView()
    {
        InitializeComponent();
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
