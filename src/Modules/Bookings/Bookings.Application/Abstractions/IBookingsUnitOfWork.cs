namespace Bookings.Application.Abstractions;

public interface IBookingsUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
