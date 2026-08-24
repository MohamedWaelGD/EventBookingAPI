using Bookings.Domain.Entities;

namespace Bookings.Application.Abstractions;

public interface IInboxMessageRepository
{
    Task<InboxMessage?> GetByConsumerAndMessageIdAsync(string consumerName, Guid messageId, CancellationToken ct = default);
    void Add(InboxMessage message);
}
