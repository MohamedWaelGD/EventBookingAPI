using Bookings.Domain.Entities;

namespace Bookings.Application.Abstractions;

public interface IOutboxMessageRepository
{
    void Add(OutboxMessage message);
    Task<List<OutboxMessage>> GetPendingBatchAsync(int batchSize, CancellationToken ct = default);
    Task<List<OutboxMessage>> GetLeaseExpiredBatchAsync(TimeSpan leaseDuration, int batchSize, CancellationToken ct = default);
    Task<int> GetPendingCountAsync(CancellationToken ct = default);
}
