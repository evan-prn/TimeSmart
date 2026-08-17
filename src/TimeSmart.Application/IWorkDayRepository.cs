using TimeSmart.Domain;

namespace TimeSmart.Application;

public interface IWorkDayRepository
{
    Task<WorkDay?> GetByDateAsync(DateOnly date, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WorkDay>> GetByDateRangeAsync(DateOnly start, DateOnly end, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WorkDay>> GetAllAsync(CancellationToken cancellationToken = default);
    Task AddAsync(WorkDay workDay, CancellationToken cancellationToken = default);
    Task UpdateAsync(WorkDay workDay, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Supprime toutes les journées et retourne le nombre de lignes effacées.</summary>
    Task<int> DeleteAllAsync(CancellationToken cancellationToken = default);
}
