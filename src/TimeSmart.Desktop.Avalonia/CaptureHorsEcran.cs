using Avalonia.Controls;
using Avalonia.Headless;
using TimeSmart.Desktop.ViewModels;
using TimeSmart.Desktop.Views;

namespace TimeSmart.Desktop;

/// <summary>
/// Rend la coque de l'application dans un PNG, hors ecran, a la taille exacte de la maquette.
/// </summary>
/// <remarks>
/// La maquette est dessinee pour 1520 x 970 points logiques. L'ecran de developpement
/// n'en offre qu'environ 1229 x 691, si bien qu'une fenetre reelle est systematiquement
/// rognee : impossible de comparer le rendu a la maquette sur une simple capture d'ecran.
///
/// La plateforme headless d'Avalonia leve la contrainte : elle cree de vraies fenetres,
/// avec styles et gabarits appliques, mais sans surface d'affichage, donc sans limite de
/// taille. Rendre directement un controle detache ne marcherait pas : faute d'etre
/// rattache a une racine, il ne recoit jamais les styles de l'application et ressort blanc.
/// </remarks>
public static class CaptureHorsEcran
{
    public const double LargeurMaquette = 1520;
    public const double HauteurMaquette = 970;

    /// <summary>Valeur d'un argument nommé, ou null s'il est absent ou sans valeur.</summary>
    public static string? Valeur(string[] arguments, string nom)
    {
        var position = Array.IndexOf(arguments, nom);
        return position >= 0 && position + 1 < arguments.Length ? arguments[position + 1] : null;
    }

    /// <summary>Lit <c>--capture &lt;chemin&gt;</c> dans les arguments de la ligne de commande.</summary>
    public static string? CheminDemande(string[] arguments) => Valeur(arguments, "--capture");

    /// <summary>Lit <c>--theme Light|Dark</c>, pour capturer une variante sans modifier les préférences.</summary>
    public static Domain.AppTheme? ThemeDemande(string[] arguments)
    {
        var position = Array.IndexOf(arguments, "--theme");
        if (position < 0 || position + 1 >= arguments.Length)
            return null;

        return Enum.TryParse<Domain.AppTheme>(arguments[position + 1], ignoreCase: true, out var theme)
            ? theme
            : null;
    }

    /// <summary>Lit <c>--parametres &lt;onglet&gt;</c> pour capturer la fenêtre Paramètres ouverte.</summary>
    public static string? OngletParametres(string[] arguments)
    {
        var position = Array.IndexOf(arguments, "--parametres");
        if (position < 0)
            return null;

        return position + 1 < arguments.Length && !arguments[position + 1].StartsWith('-')
            ? arguments[position + 1]
            : "profil";
    }

    /// <summary>Lit <c>--accent Blue|Violet|Teal|Magenta|Green</c>.</summary>
    public static Domain.AccentColor? AccentDemande(string[] arguments)
    {
        var position = Array.IndexOf(arguments, "--accent");
        if (position < 0 || position + 1 >= arguments.Length)
            return null;

        return Enum.TryParse<Domain.AccentColor>(arguments[position + 1], ignoreCase: true, out var accent)
            ? accent
            : null;
    }

    public static void Rendre(MainViewModel modele, string chemin, double largeur, double hauteur)
    {
        var fenetre = new Window
        {
            Content = new ShellView { DataContext = modele },
            Width = largeur,
            Height = hauteur,
        };

        fenetre.Show();
        fenetre.UpdateLayout();

        using var image = fenetre.CaptureRenderedFrame()
            ?? throw new InvalidOperationException("La fenetre n'a produit aucune image.");

        var dossier = Path.GetDirectoryName(Path.GetFullPath(chemin));
        if (!string.IsNullOrEmpty(dossier))
            Directory.CreateDirectory(dossier);

        image.Save(chemin);
        fenetre.Close();
    }
}
