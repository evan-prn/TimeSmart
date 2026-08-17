using TimeSmart.Domain;

namespace TimeSmart.Domain.Tests;

public class UserProfilePhotoTests
{
    private static UserProfile Defaut() => UserProfile.CreateDefault(UserProfile.SingletonId);

    [Fact]
    public void NewProfile_HasNoPhoto()
    {
        var profil = Defaut();

        Assert.False(profil.HasPhoto);
        Assert.Null(profil.PhotoData);
    }

    [Fact]
    public void SetPhoto_StoresTheBytes()
    {
        var profil = Defaut();
        var octets = new byte[] { 1, 2, 3, 4 };

        profil.SetPhoto(octets);

        Assert.True(profil.HasPhoto);
        Assert.Equal(octets, profil.PhotoData);
    }

    [Fact]
    public void SetPhoto_RejectsEmptyData()
    {
        var profil = Defaut();

        Assert.Throws<ArgumentException>(() => profil.SetPhoto([]));
    }

    [Fact]
    public void SetPhoto_RejectsOversizedData()
    {
        // Garde-fou : la base est recopiée entièrement à chaque sauvegarde automatique,
        // une photo d'appareil non réduite la ferait gonfler à chaque fermeture.
        var profil = Defaut();
        var tropGros = new byte[UserProfile.PhotoMaximumOctets + 1];

        Assert.Throws<ArgumentOutOfRangeException>(() => profil.SetPhoto(tropGros));
    }

    [Fact]
    public void SetPhoto_AcceptsExactlyTheLimit()
    {
        var profil = Defaut();
        var limite = new byte[UserProfile.PhotoMaximumOctets];

        profil.SetPhoto(limite);

        Assert.True(profil.HasPhoto);
    }

    [Fact]
    public void ClearPhoto_RemovesIt()
    {
        var profil = Defaut();
        profil.SetPhoto([1, 2, 3]);

        profil.ClearPhoto();

        Assert.False(profil.HasPhoto);
        Assert.Null(profil.PhotoData);
    }

    [Fact]
    public void UpdatingName_KeepsThePhoto()
    {
        // Non-régression : renommer ne doit pas effacer la photo, les deux passant par
        // le même enregistrement.
        var profil = Defaut();
        profil.SetPhoto([9, 9, 9]);

        profil.Update("Camille", "Durand");

        Assert.True(profil.HasPhoto);
        Assert.Equal("CD", profil.Initials);
    }
}
