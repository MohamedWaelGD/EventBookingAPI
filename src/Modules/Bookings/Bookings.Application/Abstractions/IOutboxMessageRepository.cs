using EventApp.SharedKernel;

namespace Bookings.Application.Abstractions;

public interface IOutboxMessageRepository
{
    void Add(Bookings.Domain.Entities.OutboxMessage message);
    Task<List<Bookings.Domain.Entities.OutboxMessage>> GetPendingBatchAsync(int batchSize, CancellationToken ct = default);
    Task<List<Bookings.Domain.Entities.OutboxMessage>> GetLeaseExpiredBatchAsync(TimeSpan leaseDuration, int batchSize, CancellationToken ct = default);
    Task<int> ClaimBatchForPublishingAsync(IReadOnlyList<Guid> messageIds, Guid leaseToken, TimeSpan leaseDuration, CancellationToken ct = default);
    Task<int> GetPendingCountAsync(CancellationToken ct = default);
}
