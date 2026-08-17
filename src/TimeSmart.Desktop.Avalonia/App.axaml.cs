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
            var cheminBase = Path.Combine(dossierDonnees, "timesmart.db");
            var chaineConnexion = $"Data Source={cheminBase}";

            _host = Host.CreateDefaultBuilder()
                .ConfigureServices(services =>
                {
                    services.AddTimeSmartInfrastructure(chaineConnexion);
                    services.AddSingleton<IDialogService, OverlayDialogService>();
                    services.AddSingleton<IFileDialogService, FileDialogService>();
                    services.AddSingleton<INotificationService, ToastNotificationService>();
                    services.AddSingleton(new ThemeService(this));
                    services.AddScoped(fournisseur => new DatabaseBackupService(
                        cheminBase, fournisseur.GetRequiredService<AppPreferencesService>()));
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

                // QuestPDF exige une licence déclarée avant toute génération. La licence
                // Community est gratuite en dessous d'un million de dollars de chiffre
                // d'affaires annuel, ce qui couvre l'usage personnel comme la petite
                // structure. À revoir si TimeSmart devient un produit vendu.
                QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
            }

            _host.Start();

            var arguments = desktop.Args ?? [];

            // Exports en ligne de commande : utiles pour automatiser un relevé mensuel
            // sans ouvrir l'application, et seul moyen d'éprouver les fichiers produits
            // dans un rendu hors écran, où aucune boîte de dialogue ne peut s'ouvrir.
            var cheminCsv = CaptureHorsEcran.Valeur(arguments, "--export-csv");
            var cheminPdf = CaptureHorsEcran.Valeur(arguments, "--export-pdf");
            if (cheminCsv is not null || cheminPdf is not null)
            {
                LancerExport(desktop, cheminCsv, cheminPdf);
                base.OnFrameworkInitializationCompleted();
                return;
            }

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

                LancerCapture(desktop, cheminCapture, CaptureHorsEcran.OngletParametres(arguments), arguments);
                base.OnFrameworkInitializationCompleted();
                return;
            }

            desktop.MainWindow = _host.Services.GetRequiredService<MainWindow>();
            // Exit et non ShutdownRequested : ce dernier ne se lève pas quand l'utilisateur
            // ferme simplement la dernière fenêtre, qui est pourtant le cas courant.
            desktop.Exit += (_, _) =>
            {
                SauvegarderAvantFermeture();
                _host?.Dispose();
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>
    /// Copie la base avant de fermer, si la sauvegarde automatique est active.
    /// </summary>
    /// <remarks>
    /// Attendu de façon bloquante, contrairement au reste : l'événement de fermeture ne
    /// laisse pas le temps à une continuation de s'exécuter, le processus disparaîtrait
    /// avant la fin de la copie. Un échec ne doit jamais empêcher l'application de se
    /// fermer, d'où la capture de toutes les exceptions.
    /// </remarks>
    private void SauvegarderAvantFermeture()
    {
        try
        {
            using var portee = _host!.Services.CreateScope();
            portee.ServiceProvider
                .GetRequiredService<DatabaseBackupService>()
                .SauvegarderSiActifAsync()
                .GetAwaiter()
                .GetResult();
        }
        catch (Exception ex)
        {
            JournaliserErreur(ex);
        }
    }

    /// <summary>Écrit les exports demandés puis quitte, sans ouvrir de fenêtre.</summary>
    private void LancerExport(IClassicDesktopStyleApplicationLifetime desktop, string? cheminCsv, string? cheminPdf)
    {
        desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;

        Dispatcher.UIThread.Post(async () =>
        {
            var code = 0;
            try
            {
                using var portee = _host!.Services.CreateScope();
                var exports = portee.ServiceProvider.GetRequiredService<WorkDayExportService>();

                if (cheminCsv is not null)
                {
                    var lignes = await exports.GetAllRowsAsync();
                    await CsvExportWriter.WriteAsync(cheminCsv, lignes);
                    Console.WriteLine($"CSV : {lignes.Count} journées vers {cheminCsv}");
                }

                if (cheminPdf is not null)
                {
                    var mois = (await exports.GetMonthsWithEntriesAsync()).FirstOrDefault();
                    if (mois == default)
                        throw new InvalidOperationException("Aucune journée saisie, rien à exporter.");

                    var lignes = await exports.GetMonthRowsAsync(mois.Year, mois.Month);
                    var profil = await portee.ServiceProvider
                        .GetRequiredService<UserProfileService>().GetAsync();
                    PdfExportWriter.Write(cheminPdf, lignes, mois, profil.FullName);
                    Console.WriteLine($"PDF : {lignes.Count} journées de {mois:yyyy-MM} vers {cheminPdf}");
                }
            }
            catch (Exception ex)
            {
                JournaliserErreur(ex);
                Console.Error.WriteLine(ex.Message);
                code = 1;
            }
            finally
            {
                _host?.Dispose();
                desktop.Shutdown(code);
            }
        });
    }

    /// <summary>Rend la coque dans un fichier puis quitte, sans jamais ouvrir de fenêtre.</summary>
    private void LancerCapture(
        IClassicDesktopStyleApplicationLifetime desktop, string chemin, string? ongletParametres,
        string[] desktopArgs)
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

                // Rend chaque période du graphe sans clic. On écrit la propriété que le
                // bouton radio pilote, et non le champ sous-jacent : c'est ainsi tout
                // l'enchaînement sélection, événement et rechargement qui est éprouvé,
                // et pas seulement l'affichage.
                if (CaptureHorsEcran.Valeur(desktopArgs, "--periode") is { } periode)
                {
                    switch (periode)
                    {
                        case "3mois": modele.BalanceTrend.IsThreeMonths = true; break;
                        case "annee": modele.BalanceTrend.IsYear = true; break;
                        default: modele.BalanceTrend.IsEightWeeks = true; break;
                    }

                    // Le rechargement est déclenché par un gestionnaire asynchrone : on
                    // lui laisse le temps d'aboutir avant de rendre l'image.
                    await Task.Delay(250);
                }

                // Applique une photo de profil sans passer par la boîte de dialogue,
                // qu'un rendu hors écran ne peut pas ouvrir.
                if (CaptureHorsEcran.Valeur(desktopArgs, "--photo") is { } cheminPhoto)
                {
                    var resultat = ProfilePhotoImporter.Importer(cheminPhoto);
                    if (resultat.Erreur is not null)
                        throw new InvalidOperationException(resultat.Erreur);

                    // Le même service que celui du modèle principal, et non une portée
                    // neuve : un autre contexte EF laisserait l'entité déjà chargée en
                    // cache, et la photo n'apparaîtrait qu'au prochain démarrage.
                    await _host.Services.GetRequiredService<UserProfileService>()
                        .UpdatePhotoAsync(resultat.Data);

                    await modele.LoadedCommand.ExecuteAsync(null);
                }

                // Bascule sur un autre écran. On passe par la commande de la barre
                // latérale, donc par le chargement à la demande qu'elle déclenche.
                if (CaptureHorsEcran.Valeur(desktopArgs, "--ecran") is { } ecran)
                {
                    modele.Sidebar.SetActiveNavCommand.Execute(ecran);
                    await Task.Delay(300);
                }

                // Ouvre la palette de recherche sur une requête donnée. Comme pour la
                // période, on passe par les propriétés que l'interface manipule, afin
                // d'éprouver la recherche elle-même et pas seulement sa mise en page.
                if (CaptureHorsEcran.Valeur(desktopArgs, "--recherche") is { } requete)
                {
                    modele.Search.OpenCommand.Execute(null);
                    modele.Search.Query = requete;
                    await Task.Delay(300);
                }

                if (ongletParametres is not null)
                {
                    // On n'attend pas cette tâche : elle ne se termine qu'à la fermeture
                    // du dialogue, qui n'arrivera jamais dans une capture.
                    _ = modele.OpenSettingsCommand.ExecuteAsync(null);
                    await Task.Delay(300);

                    if (_host.Services.GetRequiredService<IDialogService>().Content
                        is { DataContext: SettingsViewModel parametres })
                    {
                        // "donnees-reset" ouvre l'onglet Données confirmation dépliée :
                        // c'est le seul moyen d'en obtenir un rendu sans clic.
                        var reset = ongletParametres.EndsWith("-reset", StringComparison.Ordinal);
                        parametres.SelectTabCommand.Execute(reset ? "donnees" : ongletParametres);
                        if (reset)
                            parametres.StartResetCommand.Execute(null);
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
