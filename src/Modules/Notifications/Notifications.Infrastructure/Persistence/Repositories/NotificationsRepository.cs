using Microsoft.EntityFrameworkCore;
using Notifications.Application.Abstractions;
using Notifications.Domain.Entities;

namespace Notifications.Infrastructure.Persistence.Repositories;

public class NotificationsRepository : INotificationsRepository
{
    private readonly NotificationsDbContext _db;

    public NotificationsRepository(NotificationsDbContext db) => _db = db;

    public async Task<Notification?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _db.Notifications.FirstOrDefaultAsync(n => n.Id == id, ct);
    }

    public void Add(Notification notification)
    {
        _db.Notifications.Add(notification);
    }
}
