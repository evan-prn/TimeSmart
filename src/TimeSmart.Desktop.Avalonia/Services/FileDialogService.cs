using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;

namespace TimeSmart.Desktop.Services;

/// <summary>
/// Boîtes de dialogue de fichiers du système, via le fournisseur de stockage d'Avalonia.
/// </summary>
/// <remarks>
/// La fenêtre est résolue à l'appel et non injectée : la dépendre au conteneur créerait
/// un cycle, la fenêtre dépendant elle-même du modèle qui utilise ce service.
///
/// En l'absence de fenêtre (rendu hors écran, tests), les méthodes retournent null
/// plutôt que de lever : une capture ne doit pas échouer parce qu'un service
/// d'interface n'a personne à qui parler.
/// </remarks>
public sealed class FileDialogService : IFileDialogService
{
    private static Window? FenetrePrincipale =>
        (global::Avalonia.Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;

    public async Task<string?> AskSaveFilePathAsync(
        string suggestedName, string extension, string description, string? startingDirectory = null)
    {
        var fenetre = FenetrePrincipale;
        if (fenetre is null)
            return null;

        IStorageFolder? depart = null;
        if (!string.IsNullOrWhiteSpace(startingDirectory))
        {
            // Le dossier enregistré peut avoir été supprimé ou déplacé depuis : on le
            // recrée plutôt que d'ouvrir la boîte n'importe où.
            Directory.CreateDirectory(startingDirectory);
            depart = await fenetre.StorageProvider.TryGetFolderFromPathAsync(startingDirectory);
        }

        var fichier = await fenetre.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Enregistrer sous",
            SuggestedFileName = suggestedName,
            DefaultExtension = extension,
            ShowOverwritePrompt = true,
            SuggestedStartLocation = depart,
            FileTypeChoices =
            [
                new FilePickerFileType(description) { Patterns = [$"*.{extension}"] },
            ],
        });

        return fichier?.TryGetLocalPath();
    }

    public async Task<string?> AskOpenFilePathAsync(
        string title, string description, IReadOnlyList<string> patterns)
    {
        var fenetre = FenetrePrincipale;
        if (fenetre is null)
            return null;

        var fichiers = await fenetre.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType(description) { Patterns = [.. patterns] },
            ],
        });

        return fichiers.Count > 0 ? fichiers[0].TryGetLocalPath() : null;
    }

    public async Task<string?> AskFolderPathAsync(string title, string? startingPath = null)
    {
        var fenetre = FenetrePrincipale;
        if (fenetre is null)
            return null;

        IStorageFolder? depart = null;
        if (!string.IsNullOrWhiteSpace(startingPath) && Directory.Exists(startingPath))
            depart = await fenetre.StorageProvider.TryGetFolderFromPathAsync(startingPath);

        var dossiers = await fenetre.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = title,
            AllowMultiple = false,
            SuggestedStartLocation = depart,
        });

        return dossiers.Count > 0 ? dossiers[0].TryGetLocalPath() : null;
    }
}
