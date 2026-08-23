using Events.Domain.Entities;

namespace Events.Application.Abstractions;

public interface IEventRepository
{
    Task<Event?> GetByIdAsync(Guid id, CancellationToken ct = default);
    void Add(Event eventEntity);
    void Delete(Event eventEntity);
}

public interface IEventsUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
