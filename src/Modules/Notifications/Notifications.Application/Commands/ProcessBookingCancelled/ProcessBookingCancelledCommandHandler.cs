using MediatR;
using Microsoft.Extensions.Logging;
using Notifications.Application.Abstractions;
using Notifications.Domain.Entities;
using Notifications.Domain.Enums;

namespace Notifications.Application.Commands.ProcessBookingCancelled;

public class ProcessBookingCancelledCommandHandler(
    INotificationsRepository notificationsRepository,
    INotificationsUnitOfWork unitOfWork,
    IInboxMessageRepository inboxRepository,
    ILogger<ProcessBookingCancelledCommandHandler> logger)
    : IRequestHandler<ProcessBookingCancelledCommand>
{
    private const string ConsumerName = "NotificationsConsumer";

    public async Task Handle(
        ProcessBookingCancelledCommand request,
        CancellationToken cancellationToken)
    {
        var cancelledEvent = request.BookingCancelledEvent;

        var existingInbox = await inboxRepository.GetByConsumerAndMessageIdAsync(
            ConsumerName, cancelledEvent.MessageId, cancellationToken);

        if (existingInbox is not null)
        {
            logger.LogInformation(
                "Duplicate BookingCancelled for booking {BookingId} (MessageId {MessageId}) already processed",
                cancelledEvent.BookingId,
                cancelledEvent.MessageId);
            return;
        }

        var notification = Notification.Create(
            Guid.NewGuid(),
            cancelledEvent.UserId,
            cancelledEvent.BookingId,
            NotificationType.BookingCancellation,
            "Booking Cancelled",
            $"Your booking {cancelledEvent.BookingId} has been cancelled. Any reserved seats have been released.");

        notificationsRepository.Add(notification);

        var inboxMessage = InboxMessage.Create(
            Guid.NewGuid(),
            ConsumerName,
            cancelledEvent.MessageId,
            typeof(EventApp.Contracts.Modules.Bookings.BookingCancelledIntegrationEvent).FullName!,
            DateTime.UtcNow);
        inboxMessage.MarkProcessed();
        inboxRepository.Add(inboxMessage);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Booking cancellation notification {NotificationId} sent for booking {BookingId}",
            notification.Id,
            cancelledEvent.BookingId);
    }
}
