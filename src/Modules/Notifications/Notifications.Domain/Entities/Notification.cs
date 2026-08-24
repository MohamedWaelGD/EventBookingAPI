using EventApp.SharedKernel;
using Notifications.Domain.Enums;

namespace Notifications.Domain.Entities;

public class Notification : Entity
{
    public Guid UserId { get; private set; }
    public Guid? BookingId { get; private set; }
    public NotificationType Type { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Message { get; private set; } = string.Empty;
    public NotificationStatus Status { get; private set; }
    public bool IsRead { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? SentAt { get; private set; }
    public DateTimeOffset? ReadAt { get; private set; }

    private Notification() { }

    public static Notification Create(Guid id, Guid userId, Guid? bookingId, NotificationType type, string title, string message)
    {
        var notification = new Notification
        {
            Id = id,
            UserId = userId,
            BookingId = bookingId,
            Type = type,
            Title = title,
            Message = message,
            Status = NotificationStatus.Sent,
            IsRead = false,
            CreatedAt = DateTimeOffset.UtcNow,
            SentAt = DateTimeOffset.UtcNow
        };
        return notification;
    }

    public void MarkRead()
    {
        if (IsRead) return;
        IsRead = true;
        ReadAt = DateTimeOffset.UtcNow;
    }
}
