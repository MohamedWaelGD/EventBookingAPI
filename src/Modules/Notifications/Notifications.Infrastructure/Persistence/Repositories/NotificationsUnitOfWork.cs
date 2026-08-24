using Notifications.Application.Abstractions;
using Notifications.Infrastructure.Persistence;

namespace Notifications.Infrastructure.Persistence.Repositories;

public class NotificationsUnitOfWork : INotificationsUnitOfWork
{
    private readonly NotificationsDbContext _db;

    public NotificationsUnitOfWork(NotificationsDbContext db) => _db = db;

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _db.SaveChangesAsync(cancellationToken);
    }
}
