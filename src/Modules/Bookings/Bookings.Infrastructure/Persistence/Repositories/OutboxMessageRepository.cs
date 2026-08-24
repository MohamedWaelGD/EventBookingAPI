using Bookings.Application.Abstractions;
using Bookings.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Bookings.Infrastructure.Persistence.Repositories;

public class OutboxMessageRepository : IOutboxMessageRepository
{
    private readonly BookingsDbContext _db;

    public OutboxMessageRepository(BookingsDbContext db) => _db = db;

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

    public async Task<int> GetPendingCountAsync(CancellationToken ct = default)
    {
        return await _db.OutboxMessages.CountAsync(m => m.ProcessedAt == null, ct);
    }
}
