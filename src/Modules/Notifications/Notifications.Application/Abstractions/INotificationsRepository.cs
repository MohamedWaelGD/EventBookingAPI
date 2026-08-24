using Notifications.Domain.Entities;

namespace Notifications.Application.Abstractions;

public interface INotificationsRepository
{
    Task<Notification?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Notification?> GetByIdForUserAsync(Guid id, Guid userId, CancellationToken ct = default);
    Task<List<Notification>> GetByUserIdAsync(Guid userId, int skip, int take, CancellationToken ct = default);
    Task<int> GetCountByUserIdAsync(Guid userId, CancellationToken ct = default);
    Task<int> GetUnreadCountByUserIdAsync(Guid userId, CancellationToken ct = default);
    void Add(Notification notification);
}
