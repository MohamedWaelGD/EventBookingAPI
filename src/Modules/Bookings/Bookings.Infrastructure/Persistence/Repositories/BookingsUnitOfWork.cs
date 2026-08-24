using Bookings.Application.Abstractions;
using Bookings.Infrastructure.Persistence;

namespace Bookings.Infrastructure.Persistence.Repositories;

public class BookingsUnitOfWork : IBookingsUnitOfWork
{
    private readonly BookingsDbContext _db;

    public BookingsUnitOfWork(BookingsDbContext db) => _db = db;

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _db.SaveChangesAsync(cancellationToken);
    }
}
