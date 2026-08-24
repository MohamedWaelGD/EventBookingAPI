using Microsoft.EntityFrameworkCore;
using Notifications.Application.Abstractions;
using Notifications.Domain.Entities;

namespace Notifications.Infrastructure.Persistence.Repositories;

public class InboxMessageRepository : IInboxMessageRepository
{
    private readonly NotificationsDbContext _db;

    public InboxMessageRepository(NotificationsDbContext db) => _db = db;

    public async Task<InboxMessage?> GetByConsumerAndMessageIdAsync(string consumerName, Guid messageId, CancellationToken ct = default)
    {
        return await _db.InboxMessages
            .FirstOrDefaultAsync(m => m.ConsumerName == consumerName && m.MessageId == messageId, ct);
    }

    public void Add(InboxMessage message)
    {
        _db.InboxMessages.Add(message);
    }
}
