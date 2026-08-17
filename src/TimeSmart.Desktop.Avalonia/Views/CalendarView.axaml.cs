using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace TimeSmart.Desktop.Views;

public partial class CalendarView : UserControl
{
    public CalendarView()
    {
        InitializeComponent();
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
