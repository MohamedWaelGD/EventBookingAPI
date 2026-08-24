using Bookings.Application.Abstractions;
using Bookings.Domain.Entities;
using Bookings.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Bookings.Infrastructure.Persistence.Repositories;

public class InboxMessageRepository : IInboxMessageRepository
{
    private readonly BookingsDbContext _db;

    public InboxMessageRepository(BookingsDbContext db) => _db = db;

    public async Task<InboxMessage?> GetByConsumerAndMessageIdAsync(
        string consumerName, Guid messageId, CancellationToken ct = default)
    {
        return await _db.InboxMessages
            .FirstOrDefaultAsync(m => m.ConsumerName == consumerName && m.MessageId == messageId, ct);
    }

    public void Add(InboxMessage message)
    {
        _db.InboxMessages.Add(message);
    }
}
