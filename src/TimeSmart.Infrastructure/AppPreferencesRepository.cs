using Microsoft.EntityFrameworkCore;
using TimeSmart.Application;
using TimeSmart.Domain;

namespace TimeSmart.Infrastructure;

public sealed class AppPreferencesRepository : IAppPreferencesRepository
{
    private readonly TimeSmartDbContext _dbContext;

    public AppPreferencesRepository(TimeSmartDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<AppPreferences> GetAsync(CancellationToken cancellationToken = default)
        => await _dbContext.AppPreferences.FirstOrDefaultAsync(p => p.Id == AppPreferences.SingletonId, cancellationToken)
           ?? throw new InvalidOperationException("Les préférences n'ont pas été initialisées (seed manquant).");

    public async Task SaveAsync(AppPreferences preferences, CancellationToken cancellationToken = default)
    {
        _dbContext.AppPreferences.Update(preferences);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
