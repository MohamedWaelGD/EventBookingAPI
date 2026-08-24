using Notifications.Domain.Entities;

namespace Notifications.Application.Abstractions;

public interface IInboxMessageRepository
{
    Task<InboxMessage?> GetByConsumerAndMessageIdAsync(string consumerName, Guid messageId, CancellationToken ct = default);
    void Add(InboxMessage message);
}
