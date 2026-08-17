using Microsoft.EntityFrameworkCore;
using TimeSmart.Application;
using TimeSmart.Domain;

namespace TimeSmart.Infrastructure;

public sealed class UserProfileRepository : IUserProfileRepository
{
    private readonly TimeSmartDbContext _dbContext;

    public UserProfileRepository(TimeSmartDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<UserProfile> GetAsync(CancellationToken cancellationToken = default)
        => await _dbContext.UserProfiles.FirstOrDefaultAsync(p => p.Id == UserProfile.SingletonId, cancellationToken)
           ?? throw new InvalidOperationException("Le profil utilisateur n'a pas été initialisé (seed manquant).");

    public async Task SaveAsync(UserProfile profile, CancellationToken cancellationToken = default)
    {
        _dbContext.UserProfiles.Update(profile);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
