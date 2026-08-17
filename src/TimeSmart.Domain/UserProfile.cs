namespace TimeSmart.Domain;

public sealed class UserProfile
{
    public const int SingletonId = 1;

    public int Id { get; }
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;

    public UserProfile(int id, string firstName, string lastName)
    {
        Id = id;
        Update(firstName, lastName);
    }

    public static UserProfile CreateDefault(int id) => new(id, "Evan", "PERNOT");

    public string FullName => $"{FirstName} {LastName}";
    public string Initials => $"{FirstName[0]}{LastName[0]}".ToUpperInvariant();

    public void Update(string firstName, string lastName)
    {
        if (string.IsNullOrWhiteSpace(firstName))
            throw new ArgumentException("Le prénom est requis.", nameof(firstName));
        if (string.IsNullOrWhiteSpace(lastName))
            throw new ArgumentException("Le nom est requis.", nameof(lastName));

        FirstName = firstName.Trim();
        LastName = lastName.Trim();
    }
}
