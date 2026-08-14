using System.Windows;

namespace TimeSmart.Desktop.Services;

public interface IDialogService
{
    Task<bool> ShowAsync(FrameworkElement content);
    void Close(bool result);
}
