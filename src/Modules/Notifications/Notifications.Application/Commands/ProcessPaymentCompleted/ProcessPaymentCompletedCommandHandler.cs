using MediatR;
using Microsoft.Extensions.Logging;
using Notifications.Application.Abstractions;
using Notifications.Domain.Entities;
using Notifications.Domain.Enums;

namespace Notifications.Application.Commands.ProcessPaymentCompleted;

public class ProcessPaymentCompletedCommandHandler(
    INotificationsRepository notificationsRepository,
    INotificationsUnitOfWork unitOfWork,
    IInboxMessageRepository inboxRepository,
    ILogger<ProcessPaymentCompletedCommandHandler> logger)
    : IRequestHandler<ProcessPaymentCompletedCommand>
{
    private const string ConsumerName = "NotificationsConsumer";

    public async Task Handle(
        ProcessPaymentCompletedCommand request,
        CancellationToken cancellationToken)
    {
        var paymentEvent = request.PaymentEvent;

        var existingInbox = await inboxRepository.GetByConsumerAndMessageIdAsync(
            ConsumerName, paymentEvent.MessageId, cancellationToken);

        if (existingInbox is not null)
        {
            logger.LogInformation(
                "Duplicate PaymentCompleted for booking {BookingId} (MessageId {MessageId}) already processed",
                paymentEvent.BookingId,
                paymentEvent.MessageId);
            return;
        }

        var notificationId = Guid.NewGuid();
        var notification = Notification.Create(
            notificationId,
            paymentEvent.UserId,
            paymentEvent.BookingId,
            NotificationType.PaymentSuccess,
            "Payment Received",
            $"Your payment of {paymentEvent.Amount:C} for booking {paymentEvent.BookingId} was processed successfully.");

        notificationsRepository.Add(notification);

        var inboxMessage = InboxMessage.Create(
            Guid.NewGuid(),
            ConsumerName,
            paymentEvent.MessageId,
            typeof(EventApp.Contracts.Modules.Payments.PaymentCompletedIntegrationEvent).FullName!,
            DateTime.UtcNow);
        inboxMessage.MarkProcessed();
        inboxRepository.Add(inboxMessage);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        notification.MarkSent();
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Notification {NotificationId} sent for payment {PaymentId} on booking {BookingId}",
            notificationId,
            paymentEvent.PaymentId,
            paymentEvent.BookingId);
    }
}
