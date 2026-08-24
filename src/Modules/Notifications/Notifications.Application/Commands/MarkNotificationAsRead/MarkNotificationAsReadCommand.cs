using MediatR;

namespace Notifications.Application.Commands.MarkNotificationAsRead;

public record MarkNotificationAsReadCommand(
    Guid UserId,
    Guid NotificationId) : IRequest<MarkNotificationAsReadResponse>;

public sealed record MarkNotificationAsReadResponse(
    Guid NotificationId,
    bool IsRead,
    DateTimeOffset? ReadAt);
