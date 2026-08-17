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
}
