namespace Notifications.Application.Queries.GetMyNotifications;

public sealed record GetMyNotificationsResponse(
    List<NotificationItem> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int UnreadCount);

public sealed record NotificationItem(
    Guid Id,
    string Type,
    string Title,
    string Message,
    bool IsRead,
    Guid? BookingId,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReadAt);
