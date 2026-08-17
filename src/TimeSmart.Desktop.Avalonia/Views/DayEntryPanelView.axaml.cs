using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace TimeSmart.Desktop.Views;

public partial class DayEntryPanelView : UserControl
{
    public DayEntryPanelView()
    {
        InitializeComponent();
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
