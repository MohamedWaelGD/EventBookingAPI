using EventApp.SharedKernel;

namespace Payments.Application.Abstractions;

public interface IOutboxMessageRepository
{
    void Add(Payments.Domain.Entities.OutboxMessage message);
    Task<List<Payments.Domain.Entities.OutboxMessage>> GetPendingBatchAsync(int batchSize, CancellationToken ct = default);
    Task<List<Payments.Domain.Entities.OutboxMessage>> GetLeaseExpiredBatchAsync(TimeSpan leaseDuration, int batchSize, CancellationToken ct = default);
    Task<int> ClaimBatchForPublishingAsync(IReadOnlyList<Guid> messageIds, Guid leaseToken, TimeSpan leaseDuration, CancellationToken ct = default);
}
