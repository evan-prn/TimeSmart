using MaterialDesignThemes.Wpf;

namespace TimeSmart.Desktop.Services;

public interface INotificationService
{
    SnackbarMessageQueue MessageQueue { get; }
    void Show(string message);
}
