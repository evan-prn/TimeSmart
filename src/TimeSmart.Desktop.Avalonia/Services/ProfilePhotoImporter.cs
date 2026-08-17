using Avalonia;
using Avalonia.Media.Imaging;

namespace TimeSmart.Desktop.Services;

/// <summary>
/// Prépare une image choisie par l'utilisateur pour servir de photo de profil.
/// </summary>
/// <remarks>
/// L'image n'est jamais stockée telle quelle. Une photo d'appareil pèse plusieurs
/// mégaoctets pour un avatar affiché en 56 points : la conserver gonflerait la base,
/// que la sauvegarde automatique recopie entièrement à chaque fermeture.
///
/// Elle est donc recadrée au carré, réduite, puis réencodée en PNG. Le recadrage prend
/// le centre plutôt que de déformer : sur un portrait, étirer au carré est toujours
/// pire que rogner les bords.
///
/// Le décodage s'appuie sur Skia, qui lit les formats courants (PNG, JPEG, WEBP, BMP,
/// GIF) sans dépendance supplémentaire.
/// </remarks>
public static class ProfilePhotoImporter
{
    /// <summary>Côté de l'avatar enregistré, en pixels.</summary>
    public const int CoteEnPixels = 256;

    /// <summary>Plafond du fichier source, repris de la maquette.</summary>
    public const long TailleSourceMaximale = 2 * 1024 * 1024;

    public static IReadOnlyList<string> MotifsAcceptes { get; } =
        ["*.png", "*.jpg", "*.jpeg", "*.webp", "*.bmp"];

    public sealed record Resultat(byte[]? Data, string? Erreur);

    public static Resultat Importer(string chemin)
    {
        var fichier = new FileInfo(chemin);
        if (!fichier.Exists)
            return new Resultat(null, "Fichier introuvable.");

        if (fichier.Length > TailleSourceMaximale)
            return new Resultat(null,
                $"L'image fait {fichier.Length / 1024 / 1024:0.#} Mo, le maximum accepté est 2 Mo.");

        try
        {
            using var flux = File.OpenRead(chemin);
            using var source = new Bitmap(flux);

            var cote = Math.Min(source.PixelSize.Width, source.PixelSize.Height);
            if (cote <= 0)
                return new Resultat(null, "Image illisible.");

            // Rectangle centré du plus grand carré contenu dans l'image d'origine.
            var origineX = (source.PixelSize.Width - cote) / 2.0;
            var origineY = (source.PixelSize.Height - cote) / 2.0;
            var zoneSource = new Rect(origineX, origineY, cote, cote);

            var taille = new PixelSize(CoteEnPixels, CoteEnPixels);
            using var cible = new RenderTargetBitmap(taille, new Vector(96, 96));
            using (var contexte = cible.CreateDrawingContext())
            {
                contexte.DrawImage(source, zoneSource, new Rect(0, 0, CoteEnPixels, CoteEnPixels));
            }

            using var memoire = new MemoryStream();
            cible.Save(memoire);
            return new Resultat(memoire.ToArray(), null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new Resultat(null, "Lecture du fichier impossible.");
        }
        catch (Exception)
        {
            // Skia lève des types variés selon le format en cause ; l'utilisateur n'a
            // pas besoin du détail, seulement de savoir que l'image n'est pas exploitable.
            return new Resultat(null, "Ce fichier n'est pas une image exploitable.");
        }
    }

    /// <summary>Reconstruit une image affichable depuis les octets enregistrés.</summary>
    public static Bitmap? Charger(byte[]? data)
    {
        if (data is not { Length: > 0 })
            return null;

        try
        {
            using var memoire = new MemoryStream(data);
            return new Bitmap(memoire);
        }
        catch (Exception)
        {
            return null;
        }
    }
}
