using TimeSmart.Domain;

namespace TimeSmart.Application;

public sealed class TimeTrackingService
{
    private readonly ITimeEntryRepository _repository;
    private readonly TimeProvider _timeProvider;

    public TimeTrackingService(ITimeEntryRepository repository, TimeProvider timeProvider)
    {
        _repository = repository;
        _timeProvider = timeProvider;
    }

    public async Task<TimeEntry> StartAsync(string description, CancellationToken cancellationToken = default)
    {
        var entry = new TimeEntry(Guid.NewGuid(), description, _timeProvider.GetUtcNow());
        await _repository.AddAsync(entry, cancellationToken);
        return entry;
    }

    public async Task StopAsync(Guid entryId, CancellationToken cancellationToken = default)
    {
        var entry = await _repository.GetByIdAsync(entryId, cancellationToken)
            ?? throw new InvalidOperationException($"Session {entryId} introuvable.");

        entry.Stop(_timeProvider.GetUtcNow());
        await _repository.UpdateAsync(entry, cancellationToken);
    }

    public Task<IReadOnlyList<TimeEntry>> GetAllAsync(CancellationToken cancellationToken = default)
        => _repository.GetAllAsync(cancellationToken);
}
