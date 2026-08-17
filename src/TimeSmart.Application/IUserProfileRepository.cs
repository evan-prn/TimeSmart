using TimeSmart.Domain;

namespace TimeSmart.Application;

public interface IUserProfileRepository
{
    Task<UserProfile> GetAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(UserProfile profile, CancellationToken cancellationToken = default);
}
