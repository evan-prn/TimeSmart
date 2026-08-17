using Avalonia.Markup.Xaml.Styling;
using Avalonia.Styling;
using TimeSmart.Domain;

namespace TimeSmart.Desktop.Services;

/// <summary>
/// Applique les préférences d'apparence à l'application vivante.
/// </summary>
/// <remarks>
/// Deux mécanismes distincts, à ne pas confondre :
///
/// La variante de thème (clair ou sombre) est portée par Avalonia lui-même. La palette
/// déclare ses couleurs dans un <c>ThemeDictionaries</c>, et tout ce qui les lit en
/// <c>DynamicResource</c> se met à jour seul au changement de variante.
///
/// La couleur d'accent, elle, n'est pas une notion d'Avalonia. Chaque choix a son
/// dictionnaire (Themes/Accents/*.axaml), et changer d'accent revient à échanger le
/// dictionnaire fusionné au sommet des ressources de l'application.
/// </remarks>
public sealed class ThemeService
{
    private static readonly Uri BaseAssembly = new("avares://TimeSmart.Desktop.Avalonia/");

    private readonly global::Avalonia.Application _application;
    private ResourceInclude? _accentApplique;

    public ThemeService(global::Avalonia.Application application)
    {
        _application = application;
    }

    public void Apply(AppPreferences preferences)
    {
        ApplyTheme(preferences.Theme);
        ApplyAccent(preferences.Accent);
    }

    public void ApplyTheme(AppTheme theme)
    {
        _application.RequestedThemeVariant = theme switch
        {
            AppTheme.Light => ThemeVariant.Light,
            AppTheme.Dark => ThemeVariant.Dark,
            // "Default" suit la variante configurée dans Windows.
            _ => ThemeVariant.Default,
        };
    }

    public void ApplyAccent(AccentColor accent)
    {
        var dictionnaire = new ResourceInclude(BaseAssembly)
        {
            Source = new Uri($"avares://TimeSmart.Desktop.Avalonia/Themes/Accents/{accent}.axaml"),
        };

        // On retire l'accent précédent avant d'ajouter le nouveau : empilés, ils
        // fonctionneraient encore (le dernier gagne) mais la liste grandirait à chaque
        // changement.
        if (_accentApplique is not null)
            _application.Resources.MergedDictionaries.Remove(_accentApplique);

        _application.Resources.MergedDictionaries.Add(dictionnaire);
        _accentApplique = dictionnaire;
    }
}
