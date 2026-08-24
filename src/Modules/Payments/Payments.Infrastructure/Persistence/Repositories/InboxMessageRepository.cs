using Microsoft.EntityFrameworkCore;
using Payments.Application.Abstractions;
using Payments.Domain.Entities;

namespace Payments.Infrastructure.Persistence.Repositories;

public class InboxMessageRepository : IInboxMessageRepository
{
    private readonly PaymentsDbContext _db;

    public InboxMessageRepository(PaymentsDbContext db) => _db = db;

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
