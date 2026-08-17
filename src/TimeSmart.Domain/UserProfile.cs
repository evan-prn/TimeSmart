namespace TimeSmart.Domain;

public sealed class UserProfile
{
    public const int SingletonId = 1;

    /// <summary>
    /// Taille maximale acceptée pour la photo enregistrée.
    /// </summary>
    /// <remarks>
    /// La couche de présentation réduit l'image avant d'arriver ici, une photo d'avatar
    /// pesant alors quelques dizaines de kilooctets. Ce plafond n'est donc pas une
    /// contrainte d'usage mais un garde-fou : il empêche qu'un appelant distrait stocke
    /// une photo d'appareil de plusieurs mégaoctets dans une base SQLite qui est copiée
    /// entièrement à chaque sauvegarde.
    /// </remarks>
    public const int PhotoMaximumOctets = 512 * 1024;

    public int Id { get; }
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;

    /// <summary>Photo de profil encodée, ou null si l'utilisateur n'en a pas défini.</summary>
    public byte[]? PhotoData { get; private set; }

    public UserProfile(int id, string firstName, string lastName)
    {
        Id = id;
        Update(firstName, lastName);
    }

    public static UserProfile CreateDefault(int id) => new(id, "Evan", "PERNOT");

    public string FullName => $"{FirstName} {LastName}";
    public string Initials => $"{FirstName[0]}{LastName[0]}".ToUpperInvariant();

    public bool HasPhoto => PhotoData is { Length: > 0 };

    public void Update(string firstName, string lastName)
    {
        if (string.IsNullOrWhiteSpace(firstName))
            throw new ArgumentException("Le prénom est requis.", nameof(firstName));
        if (string.IsNullOrWhiteSpace(lastName))
            throw new ArgumentException("Le nom est requis.", nameof(lastName));

        FirstName = firstName.Trim();
        LastName = lastName.Trim();
    }

    public void SetPhoto(byte[] photoData)
    {
        if (photoData.Length == 0)
            throw new ArgumentException("La photo est vide.", nameof(photoData));

        if (photoData.Length > PhotoMaximumOctets)
            throw new ArgumentOutOfRangeException(
                nameof(photoData),
                $"La photo dépasse {PhotoMaximumOctets / 1024} Ko une fois encodée.");

        PhotoData = photoData;
    }

    public void ClearPhoto() => PhotoData = null;
}
