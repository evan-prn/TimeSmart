using System.IO;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using TimeSmart.Desktop.Services;
using TimeSmart.Desktop.ViewModels;
using TimeSmart.Infrastructure;

namespace TimeSmart.Desktop;

// Base class qualifiée en toutes lettres : "TimeSmart.Application" est aussi le nom du projet
// voisin référencé, et l'espace de noms enclosant fait primer ce nom sur le "using System.Windows;".
public partial class App : System.Windows.Application
{
    private IHost? _host;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Sans ce handler, une exception non gérée sur le thread UI (ex: dans un "async void"
        // d'un gestionnaire d'événement) ferme l'application sans aucun message.
        DispatcherUnhandledException += OnDispatcherUnhandledException;

        var appDataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TimeSmart");
        Directory.CreateDirectory(appDataFolder);
        var connectionString = $"Data Source={Path.Combine(appDataFolder, "timesmart.db")}";

        _host = Host.CreateDefaultBuilder()
            .ConfigureServices(services =>
            {
                services.AddTimeSmartInfrastructure(connectionString);
                services.AddSingleton<IDialogService, DialogService>();
                services.AddSingleton<INotificationService, NotificationService>();
                services.AddSingleton<MainViewModel>();
                services.AddSingleton<MainWindow>();
            })
            .Build();

        using (var scope = _host.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<TimeSmartDbContext>();
            dbContext.Database.Migrate();
        }

        _host.Start();

        var mainWindow = _host.Services.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _host?.Dispose();
        base.OnExit(e);
    }

    private void OnDispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(
            $"Une erreur est survenue et a été ignorée :\n\n{e.Exception.Message}",
            "TimeSmart",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
    }
}
