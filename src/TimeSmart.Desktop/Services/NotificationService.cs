using MaterialDesignThemes.Wpf;

namespace TimeSmart.Desktop.Services;

public sealed class NotificationService : INotificationService
{

    private const string logo_check = "✓";

    public SnackbarMessageQueue MessageQueue { get; } = new(TimeSpan.FromSeconds(3));

    // Préfixe "✓ " pour se rapprocher du badge d'icône verte du mockup, sans template Snackbar
    // custom (léger, cohérent avec l'usage actuel : toutes les notifications sont des confirmations).
    public void Show(string message) => MessageQueue.Enqueue($"{logo_check}  {message}");
}
