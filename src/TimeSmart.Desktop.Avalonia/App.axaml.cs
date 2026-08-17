using System.IO;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using TimeSmart.Application;
using TimeSmart.Desktop.Services;
using TimeSmart.Desktop.ViewModels;
using TimeSmart.Desktop.Views;
using TimeSmart.Infrastructure;

namespace TimeSmart.Desktop;

// Classe de base qualifiée en toutes lettres : "TimeSmart.Application" est aussi le nom
// du projet voisin référencé, et le namespace enclosant fait primer ce nom sur la classe
// Avalonia.Application.
public partial class App : global::Avalonia.Application
{
    private IHost? _host;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Une exception ici laisserait une fenêtre fantôme sans message : on la trace
            // sur disque, faute de boîte de dialogue native dans Avalonia.
            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
                JournaliserErreur(e.ExceptionObject as Exception);

            var dossierDonnees = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "TimeSmart");
            Directory.CreateDirectory(dossierDonnees);
            var chaineConnexion = $"Data Source={Path.Combine(dossierDonnees, "timesmart.db")}";

            _host = Host.CreateDefaultBuilder()
                .ConfigureServices(services =>
                {
                    services.AddTimeSmartInfrastructure(chaineConnexion);
                    services.AddSingleton<IDialogService, OverlayDialogService>();
                    services.AddSingleton<INotificationService, ToastNotificationService>();
                    services.AddSingleton(new ThemeService(this));
                    services.AddSingleton<MainViewModel>();
                    services.AddSingleton<MainWindow>();
                })
                .Build();

            using (var portee = _host.Services.CreateScope())
            {
                var contexte = portee.ServiceProvider.GetRequiredService<TimeSmartDbContext>();
                contexte.Database.Migrate();

                // L'apparence est appliquée avant l'ouverture de la fenêtre : la basculer
                // après provoquerait un bref affichage dans le mauvais thème.
                var preferences = portee.ServiceProvider
                    .GetRequiredService<AppPreferencesService>()
                    .GetAsync().GetAwaiter().GetResult();
                _host.Services.GetRequiredService<ThemeService>().Apply(preferences);
                // Fixé avant toute construction de ViewModel, sinon le premier rendu
                // afficherait des durées au format précédent.
                DurationFormatter.CurrentFormat = preferences.DurationFormat;
            }

            _host.Start();

            var arguments = desktop.Args ?? [];
            var cheminCapture = CaptureHorsEcran.CheminDemande(arguments);
            if (cheminCapture is not null)
            {
                // Permet de rendre les deux variantes sans toucher aux préférences
                // enregistrées : « --theme Dark ».
                var apparence = _host.Services.GetRequiredService<ThemeService>();
                if (CaptureHorsEcran.ThemeDemande(arguments) is { } themeForce)
                    apparence.ApplyTheme(themeForce);
                if (CaptureHorsEcran.AccentDemande(arguments) is { } accentForce)
                    apparence.ApplyAccent(accentForce);

                LancerCapture(desktop, cheminCapture, CaptureHorsEcran.OngletParametres(arguments));
                base.OnFrameworkInitializationCompleted();
                return;
            }

            desktop.MainWindow = _host.Services.GetRequiredService<MainWindow>();
            desktop.ShutdownRequested += (_, _) => _host?.Dispose();
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>Rend la coque dans un fichier puis quitte, sans jamais ouvrir de fenêtre.</summary>
    private void LancerCapture(IClassicDesktopStyleApplicationLifetime desktop, string chemin, string? ongletParametres)
    {
        // Sans fenêtre, le mode d'arrêt par défaut (à la fermeture de la dernière fenêtre)
        // ne s'appliquerait jamais : on prend la main sur l'arrêt.
        desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;

        // Le chargement lit la base de façon asynchrone. On le poste sur la boucle de
        // messages plutôt que de l'attendre ici : attendre bloquerait le thread qui doit
        // justement exécuter les continuations, et figerait l'application.
        Dispatcher.UIThread.Post(async () =>
        {
            var code = 0;
            try
            {
                var modele = _host!.Services.GetRequiredService<MainViewModel>();
                await modele.LoadedCommand.ExecuteAsync(null);

                if (ongletParametres is not null)
                {
                    // On n'attend pas cette tâche : elle ne se termine qu'à la fermeture
                    // du dialogue, qui n'arrivera jamais dans une capture.
                    _ = modele.OpenSettingsCommand.ExecuteAsync(null);
                    await Task.Delay(300);

                    if (_host.Services.GetRequiredService<IDialogService>().Content
                        is { DataContext: SettingsViewModel parametres })
                    {
                        parametres.SelectTabCommand.Execute(ongletParametres);
                    }
                }

                CaptureHorsEcran.Rendre(
                    modele, chemin, CaptureHorsEcran.LargeurMaquette, CaptureHorsEcran.HauteurMaquette);
                Console.WriteLine($"Capture écrite : {chemin}");
            }
            catch (Exception ex)
            {
                JournaliserErreur(ex);
                Console.Error.WriteLine(ex);
                code = 1;
            }
            finally
            {
                _host?.Dispose();
                desktop.Shutdown(code);
            }
        });
    }

    private static void JournaliserErreur(Exception? exception)
    {
        if (exception is null)
            return;

        try
        {
            var chemin = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "TimeSmart",
                "erreurs.log");
            File.AppendAllText(chemin, $"{DateTime.Now:u}{Environment.NewLine}{exception}{Environment.NewLine}{Environment.NewLine}");
        }
        catch (IOException)
        {
            // Journaliser l'échec de la journalisation n'apporterait rien.
        }
    }
}
