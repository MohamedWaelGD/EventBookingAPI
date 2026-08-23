using Venues.Application.Abstractions;
using Venues.Infrastructure.Persistence;

namespace Venues.Infrastructure.Persistence;

public class VenuesUnitOfWork : IVenuesUnitOfWork
{
    private readonly VenuesDbContext _db;

    public VenuesUnitOfWork(VenuesDbContext db) => _db = db;

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _db.SaveChangesAsync(cancellationToken);
    }
}
