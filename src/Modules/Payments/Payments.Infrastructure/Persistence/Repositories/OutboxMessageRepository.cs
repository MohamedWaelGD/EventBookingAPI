using Microsoft.EntityFrameworkCore;
using Payments.Application.Abstractions;
using Payments.Domain.Entities;

namespace Payments.Infrastructure.Persistence.Repositories;

public class OutboxMessageRepository : IOutboxMessageRepository
{
    private readonly PaymentsDbContext _db;

    public OutboxMessageRepository(PaymentsDbContext db) => _db = db;

    public void Add(OutboxMessage message)
    {
        _db.OutboxMessages.Add(message);
    }

    public async Task<List<OutboxMessage>> GetPendingBatchAsync(int batchSize, CancellationToken ct = default)
    {
        return await _db.OutboxMessages
            .Where(m => m.ProcessedAt == null && m.NextAttemptAt <= DateTime.UtcNow)
            .OrderBy(m => m.NextAttemptAt)
            .Take(batchSize)
            .ToListAsync(ct);
    }

    public async Task<List<OutboxMessage>> GetLeaseExpiredBatchAsync(TimeSpan leaseDuration, int batchSize, CancellationToken ct = default)
    {
        var cutoff = DateTime.UtcNow.Add(-leaseDuration);
        return await _db.OutboxMessages
            .Where(m => m.ProcessedAt == null && m.LeaseExpiresAt != null && m.LeaseExpiresAt < cutoff)
            .OrderBy(m => m.NextAttemptAt)
            .Take(batchSize)
            .ToListAsync(ct);
    }

    public async Task<int> ClaimBatchForPublishingAsync(
        IReadOnlyList<Guid> messageIds, Guid leaseToken, TimeSpan leaseDuration, CancellationToken ct = default)
    {
        var leaseExpiresAt = DateTime.UtcNow.Add(leaseDuration);
        return await _db.OutboxMessages
            .Where(m => messageIds.Contains(m.Id)
                && m.ProcessedAt == null
                && (m.LeaseToken == null || m.LeaseExpiresAt < DateTime.UtcNow))
            .ExecuteUpdateAsync(s => s
                .SetProperty(m => m.LeaseToken, leaseToken)
                .SetProperty(m => m.LeaseExpiresAt, leaseExpiresAt), ct);
    }
}
