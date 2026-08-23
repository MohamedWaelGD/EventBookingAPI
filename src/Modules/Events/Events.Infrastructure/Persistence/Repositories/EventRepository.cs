using Events.Application.Abstractions;
using Events.Domain.Entities;
using Events.Infrastructure.Persistence;

namespace Events.Infrastructure.Persistence.Repositories;

public class EventRepository : IEventRepository
{
    private readonly EventsDbContext _db;

    public EventRepository(EventsDbContext db) => _db = db;

    public async Task<Event?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _db.Events.FindAsync(id);
    }

    public void Add(Event eventEntity)
    {
        _db.Events.Add(eventEntity);
    }

    public void Delete(Event eventEntity)
    {
        _db.Events.Remove(eventEntity);
    }
}

public class EventsUnitOfWork : IEventsUnitOfWork
{
    private readonly EventsDbContext _db;

    public EventsUnitOfWork(EventsDbContext db) => _db = db;

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _db.SaveChangesAsync(cancellationToken);
    }
}
