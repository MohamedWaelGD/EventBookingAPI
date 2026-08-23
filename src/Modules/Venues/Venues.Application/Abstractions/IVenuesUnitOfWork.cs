namespace Venues.Application.Abstractions;

public interface IVenuesUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
