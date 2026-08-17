using TimeSmart.Domain;

namespace TimeSmart.Application;

public sealed class UserProfileService
{
    private readonly IUserProfileRepository _repository;

    public UserProfileService(IUserProfileRepository repository)
    {
        _repository = repository;
    }

    public Task<UserProfile> GetAsync(CancellationToken cancellationToken = default)
        => _repository.GetAsync(cancellationToken);

    public async Task UpdateAsync(string firstName, string lastName, CancellationToken cancellationToken = default)
    {
        var profile = await _repository.GetAsync(cancellationToken);
        profile.Update(firstName, lastName);
        await _repository.SaveAsync(profile, cancellationToken);
    }

    /// <summary>Enregistre la photo de profil, ou la retire si <paramref name="photoData"/> est null.</summary>
    public async Task UpdatePhotoAsync(byte[]? photoData, CancellationToken cancellationToken = default)
    {
        var profile = await _repository.GetAsync(cancellationToken);

        if (photoData is { Length: > 0 })
            profile.SetPhoto(photoData);
        else
            profile.ClearPhoto();

        await _repository.SaveAsync(profile, cancellationToken);
    }
}
