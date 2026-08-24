namespace Events.Application.Abstractions;

public interface IEventsUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
