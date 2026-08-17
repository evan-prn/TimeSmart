namespace TimeSmart.Domain;

/// <summary>
/// Couleurs d'accent proposées par la maquette, dans son ordre d'affichage.
/// </summary>
/// <remarks>
/// Les teintes elles-mêmes vivent dans la palette de la couche de présentation : le
/// domaine n'a pas à connaître de valeurs colorimétriques, seulement le choix exprimé.
/// </remarks>
public enum AccentColor
{
    Blue = 0,
    Violet = 1,
    Teal = 2,
    Magenta = 3,
    Green = 4,
}
