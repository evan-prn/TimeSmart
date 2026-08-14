using System.Windows;
using MaterialDesignThemes.Wpf;

namespace TimeSmart.Desktop.Services;

public sealed class DialogService : IDialogService
{
    public const string DialogHostId = "RootDialog";

    public async Task<bool> ShowAsync(FrameworkElement content)
    {
        var result = await DialogHost.Show(content, DialogHostId);
        return result is true;
    }

    public void Close(bool result) => DialogHost.Close(DialogHostId, result);
}
