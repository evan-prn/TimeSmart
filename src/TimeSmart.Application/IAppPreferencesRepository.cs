using TimeSmart.Domain;

namespace TimeSmart.Application;

public interface IAppPreferencesRepository
{
    Task<AppPreferences> GetAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(AppPreferences preferences, CancellationToken cancellationToken = default);
}
