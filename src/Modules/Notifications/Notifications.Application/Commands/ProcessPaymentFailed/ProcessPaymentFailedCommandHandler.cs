using MediatR;
using Microsoft.Extensions.Logging;
using Notifications.Application.Abstractions;
using Notifications.Domain.Entities;
using Notifications.Domain.Enums;

namespace Notifications.Application.Commands.ProcessPaymentFailed;

public class ProcessPaymentFailedCommandHandler(
    INotificationsRepository notificationsRepository,
    INotificationsUnitOfWork unitOfWork,
    IInboxMessageRepository inboxRepository,
    ILogger<ProcessPaymentFailedCommandHandler> logger)
    : IRequestHandler<ProcessPaymentFailedCommand>
{
    private const string ConsumerName = "NotificationsConsumer";

    public async Task Handle(
        ProcessPaymentFailedCommand request,
        CancellationToken cancellationToken)
    {
        var paymentEvent = request.PaymentFailedEvent;

        var existingInbox = await inboxRepository.GetByConsumerAndMessageIdAsync(
            ConsumerName, paymentEvent.MessageId, cancellationToken);

        if (existingInbox is not null)
        {
            logger.LogInformation(
                "Duplicate PaymentFailed for booking {BookingId} (MessageId {MessageId}) already processed",
                paymentEvent.BookingId,
                paymentEvent.MessageId);
            return;
        }

        var notificationId = Guid.NewGuid();
        var notification = Notification.Create(
            notificationId,
            paymentEvent.UserId,
            paymentEvent.BookingId,
            NotificationType.PaymentFailure,
            "Payment Failed",
            $"Your payment of {paymentEvent.Amount:C} for booking {paymentEvent.BookingId} failed: {paymentEvent.Reason}. You can retry before the reservation expires.");

        notificationsRepository.Add(notification);

        var inboxMessage = InboxMessage.Create(
            Guid.NewGuid(),
            ConsumerName,
            paymentEvent.MessageId,
            typeof(EventApp.Contracts.Modules.Payments.PaymentFailedIntegrationEvent).FullName!,
            DateTime.UtcNow);
        inboxMessage.MarkProcessed();
        inboxRepository.Add(inboxMessage);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        notification.MarkSent();
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Payment failure notification {NotificationId} sent for booking {BookingId}",
            notificationId,
            paymentEvent.BookingId);
    }
}
