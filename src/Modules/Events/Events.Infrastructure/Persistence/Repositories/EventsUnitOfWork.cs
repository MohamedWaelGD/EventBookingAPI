using Events.Application.Abstractions;
using Events.Infrastructure.Persistence;

namespace Events.Infrastructure.Persistence.Repositories;

public class EventsUnitOfWork : IEventsUnitOfWork
{
    private readonly EventsDbContext _db;

    public EventsUnitOfWork(EventsDbContext db) => _db = db;

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _db.SaveChangesAsync(cancellationToken);
    }
}
