using EventApp.SharedKernel;
using MediatR;
using Microsoft.Extensions.Logging;
using Notifications.Application.Abstractions;

namespace Notifications.Application.Commands.MarkNotificationAsRead;

public class MarkNotificationAsReadCommandHandler(
    INotificationsRepository notificationsRepository,
    INotificationsUnitOfWork unitOfWork,
    ILogger<MarkNotificationAsReadCommandHandler> logger)
    : IRequestHandler<MarkNotificationAsReadCommand, MarkNotificationAsReadResponse>
{
    public async Task<MarkNotificationAsReadResponse> Handle(
        MarkNotificationAsReadCommand request,
        CancellationToken cancellationToken)
    {
        var notification = await notificationsRepository.GetByIdForUserAsync(
            request.NotificationId, request.UserId, cancellationToken)
            ?? throw new NotFoundException($"Notification {request.NotificationId} not found.");

        notification.MarkRead();

        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Notification {NotificationId} marked as read by user {UserId}",
            request.NotificationId,
            request.UserId);

        return new MarkNotificationAsReadResponse(
            notification.Id,
            notification.IsRead,
            notification.ReadAt);
    }
}
