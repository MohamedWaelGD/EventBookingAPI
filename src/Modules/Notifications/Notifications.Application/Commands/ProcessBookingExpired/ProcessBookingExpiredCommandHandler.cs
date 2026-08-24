using MediatR;
using Microsoft.Extensions.Logging;
using Notifications.Application.Abstractions;
using Notifications.Domain.Entities;
using Notifications.Domain.Enums;

namespace Notifications.Application.Commands.ProcessBookingExpired;

public class ProcessBookingExpiredCommandHandler(
    INotificationsRepository notificationsRepository,
    INotificationsUnitOfWork unitOfWork,
    IInboxMessageRepository inboxRepository,
    ILogger<ProcessBookingExpiredCommandHandler> logger)
    : IRequestHandler<ProcessBookingExpiredCommand>
{
    private const string ConsumerName = "NotificationsConsumer";

    public async Task Handle(
        ProcessBookingExpiredCommand request,
        CancellationToken cancellationToken)
    {
        var expiredEvent = request.BookingExpiredEvent;

        var existingInbox = await inboxRepository.GetByConsumerAndMessageIdAsync(
            ConsumerName, expiredEvent.MessageId, cancellationToken);

        if (existingInbox is not null)
        {
            logger.LogInformation(
                "Duplicate BookingExpired for booking {BookingId} (MessageId {MessageId}) already processed",
                expiredEvent.BookingId,
                expiredEvent.MessageId);
            return;
        }

        var notification = Notification.Create(
            Guid.NewGuid(),
            expiredEvent.UserId,
            expiredEvent.BookingId,
            NotificationType.BookingExpiry,
            "Booking Expired",
            $"Your pending booking {expiredEvent.BookingId} has expired because payment was not completed within the reservation window. The reserved seats have been released.");

        notificationsRepository.Add(notification);

        var inboxMessage = InboxMessage.Create(
            Guid.NewGuid(),
            ConsumerName,
            expiredEvent.MessageId,
            typeof(EventApp.Contracts.Modules.Bookings.BookingExpiredIntegrationEvent).FullName!,
            DateTime.UtcNow);
        inboxMessage.MarkProcessed();
        inboxRepository.Add(inboxMessage);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Booking expiry notification {NotificationId} sent for booking {BookingId}",
            notification.Id,
            expiredEvent.BookingId);
    }
}
