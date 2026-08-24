using Payments.Application.Abstractions;
using Payments.Infrastructure.Persistence;

namespace Payments.Infrastructure.Persistence.Repositories;

public class PaymentsUnitOfWork : IPaymentsUnitOfWork
{
    private readonly PaymentsDbContext _db;

    public PaymentsUnitOfWork(PaymentsDbContext db) => _db = db;

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _db.SaveChangesAsync(cancellationToken);
    }
}
