using Notifications.Domain.Entities;

namespace Notifications.Application.Abstractions;

public interface INotificationsRepository
{
    Task<Notification?> GetByIdAsync(Guid id, CancellationToken ct = default);
    void Add(Notification notification);
}
