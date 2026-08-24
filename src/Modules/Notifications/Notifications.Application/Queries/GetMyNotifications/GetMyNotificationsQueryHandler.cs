using MediatR;
using Notifications.Application.Abstractions;

namespace Notifications.Application.Queries.GetMyNotifications;

public class GetMyNotificationsQueryHandler(
    INotificationsRepository notificationsRepository)
    : IRequestHandler<GetMyNotificationsQuery, GetMyNotificationsResponse>
{
    public async Task<GetMyNotificationsResponse> Handle(
        GetMyNotificationsQuery request,
        CancellationToken cancellationToken)
    {
        var skip = (request.Page - 1) * request.PageSize;

        var notifications = await notificationsRepository.GetByUserIdAsync(
            request.UserId, skip, request.PageSize, cancellationToken);

        var totalCount = await notificationsRepository.GetCountByUserIdAsync(
            request.UserId, cancellationToken);

        var unreadCount = await notificationsRepository.GetUnreadCountByUserIdAsync(
            request.UserId, cancellationToken);

        var items = notifications.Select(n => new NotificationItem(
            n.Id,
            n.Type.ToString(),
            n.Title,
            n.Message,
            n.IsRead,
            n.BookingId,
            n.CreatedAt,
            n.ReadAt)).ToList();

        return new GetMyNotificationsResponse(
            items,
            totalCount,
            request.Page,
            request.PageSize,
            unreadCount);
    }
}
