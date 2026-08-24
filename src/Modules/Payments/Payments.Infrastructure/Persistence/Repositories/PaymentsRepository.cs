using Microsoft.EntityFrameworkCore;
using Payments.Application.Abstractions;
using Payments.Domain.Entities;

namespace Payments.Infrastructure.Persistence.Repositories;

public class PaymentsRepository : IPaymentsRepository
{
    private readonly PaymentsDbContext _db;

    public PaymentsRepository(PaymentsDbContext db) => _db = db;

    public async Task<Payment?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _db.Payments.FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    public async Task<Payment?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken ct = default)
    {
        return await _db.Payments.FirstOrDefaultAsync(p => p.IdempotencyKey == idempotencyKey, ct);
    }

    public void Add(Payment payment)
    {
        _db.Payments.Add(payment);
    }
}
