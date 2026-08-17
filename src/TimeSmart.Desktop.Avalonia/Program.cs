using Avalonia;
using Avalonia.Headless;

namespace TimeSmart.Desktop;

internal static class Program
{
    // Ne rien appeler d'Avalonia avant AppMain : le framework n'est pas encore initialisé.
    [STAThread]
    public static void Main(string[] args)
    {
        var constructeur = CaptureHorsEcran.CheminDemande(args) is not null
            ? BuildCaptureApp()
            : BuildAvaloniaApp();

        constructeur.StartWithClassicDesktopLifetime(args);
    }

    // Référencée par le concepteur visuel, ne pas renommer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .LogToTrace();

    /// <summary>
    /// Plateforme sans surface d'affichage, utilisée pour rendre l'interface à la taille
    /// de la maquette sans être bridé par la résolution de l'écran.
    /// </summary>
    /// <remarks>
    /// <c>UseHeadlessDrawing = false</c> est indispensable : par défaut la plateforme
    /// headless ignore le dessin et ne produirait qu'une image vide. On lui impose le
    /// rendu Skia, le même que celui de l'application réelle.
    /// </remarks>
    private static AppBuilder BuildCaptureApp()
        => AppBuilder.Configure<App>()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
            .UseSkia()
            .LogToTrace();
}
