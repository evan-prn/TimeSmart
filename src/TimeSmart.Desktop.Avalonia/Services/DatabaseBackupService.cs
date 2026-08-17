using TimeSmart.Application;

namespace TimeSmart.Desktop.Services;

/// <summary>
/// Copie la base SQLite à la fermeture, quand la sauvegarde automatique est active.
/// </summary>
/// <remarks>
/// La copie se fait à la fermeture et non en continu : SQLite écrit dans un fichier
/// unique, et une copie pendant que l'application y écrit produirait une sauvegarde
/// potentiellement incohérente. À la fermeture, toutes les transactions sont terminées.
///
/// Les anciennes copies sont limitées en nombre. Sans rotation, un an d'usage quotidien
/// laisserait trois cents fichiers dans un dossier que personne ne nettoie.
/// </remarks>
public sealed class DatabaseBackupService
{
    private const int CopiesConservees = 10;
    private const string PrefixeCopie = "timesmart-";

    private readonly string _cheminBase;
    private readonly AppPreferencesService _preferencesService;

    public DatabaseBackupService(string cheminBase, AppPreferencesService preferencesService)
    {
        _cheminBase = cheminBase;
        _preferencesService = preferencesService;
    }

    /// <summary>Dossier des sauvegardes, dérivé du dossier d'export choisi.</summary>
    public static string DossierSauvegardes(string? dossierExport)
    {
        var racine = string.IsNullOrWhiteSpace(dossierExport)
            ? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TimeSmart")
            : dossierExport;

        return Path.Combine(racine, "sauvegardes");
    }

    /// <summary>
    /// Effectue la copie si le réglage est actif. Retourne le chemin écrit, ou null.
    /// </summary>
    public async Task<string?> SauvegarderSiActifAsync(CancellationToken cancellationToken = default)
    {
        var preferences = await _preferencesService.GetAsync(cancellationToken);
        if (!preferences.AutoBackupEnabled || !File.Exists(_cheminBase))
            return null;

        var dossier = DossierSauvegardes(preferences.ExportDirectory);
        Directory.CreateDirectory(dossier);

        var cible = Path.Combine(dossier, $"{PrefixeCopie}{DateTime.Now:yyyy-MM-dd_HHmmss}.db");
        File.Copy(_cheminBase, cible, overwrite: true);

        Nettoyer(dossier);
        return cible;
    }

    private static void Nettoyer(string dossier)
    {
        var copies = Directory
            .EnumerateFiles(dossier, $"{PrefixeCopie}*.db")
            .OrderByDescending(f => f)
            .Skip(CopiesConservees)
            .ToArray();

        foreach (var ancienne in copies)
        {
            // Une copie verrouillée ou déjà supprimée ne doit pas empêcher la fermeture
            // de l'application.
            try
            {
                File.Delete(ancienne);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
