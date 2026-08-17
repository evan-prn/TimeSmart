namespace TimeSmart.Desktop.Services;

public interface IFileDialogService
{
    /// <summary>Demande où enregistrer un fichier. Retourne null si l'utilisateur annule.</summary>
    /// <param name="startingDirectory">
    /// Dossier proposé à l'ouverture. C'est ce qui donne son sens au réglage « Dossier
    /// d'export » : sans lui, le choix enregistré ne servirait à rien.
    /// </param>
    Task<string?> AskSaveFilePathAsync(
        string suggestedName, string extension, string description, string? startingDirectory = null);

    /// <summary>Demande un dossier. Retourne null si l'utilisateur annule.</summary>
    Task<string?> AskFolderPathAsync(string title, string? startingPath = null);

    /// <summary>Demande un fichier existant. Retourne null si l'utilisateur annule.</summary>
    Task<string?> AskOpenFilePathAsync(string title, string description, IReadOnlyList<string> patterns);
}
