namespace TimeSmart.Desktop.Services;

public interface IFileDialogService
{
    /// <summary>Demande où enregistrer un fichier. Retourne null si l'utilisateur annule.</summary>
    Task<string?> AskSaveFilePathAsync(string suggestedName, string extension, string description);

    /// <summary>Demande un dossier. Retourne null si l'utilisateur annule.</summary>
    Task<string?> AskFolderPathAsync(string title, string? startingPath = null);
}
