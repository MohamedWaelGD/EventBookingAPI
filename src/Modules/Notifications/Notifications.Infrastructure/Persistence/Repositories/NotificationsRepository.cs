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

    public async Task<Notification?> GetByIdForUserAsync(Guid id, Guid userId, CancellationToken ct = default)
    {
        return await _db.Notifications.FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId, ct);
    }

    public async Task<List<Notification>> GetByUserIdAsync(Guid userId, int skip, int take, CancellationToken ct = default)
    {
        return await _db.Notifications
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync(ct);
    }

    public async Task<int> GetCountByUserIdAsync(Guid userId, CancellationToken ct = default)
    {
        return await _db.Notifications.CountAsync(n => n.UserId == userId, ct);
    }

    public async Task<int> GetUnreadCountByUserIdAsync(Guid userId, CancellationToken ct = default)
    {
        return await _db.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead, ct);
    }

    public void Add(Notification notification)
    {
        _db.Notifications.Add(notification);
    }
}
