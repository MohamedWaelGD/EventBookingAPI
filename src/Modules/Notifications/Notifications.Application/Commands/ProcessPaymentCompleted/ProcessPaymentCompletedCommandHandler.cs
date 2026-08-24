using MediatR;
using Microsoft.Extensions.Logging;
using Notifications.Application.Abstractions;
using Notifications.Domain.Entities;
using Notifications.Domain.Enums;

namespace Notifications.Application.Commands.ProcessPaymentCompleted;

public class ProcessPaymentCompletedCommandHandler(
    INotificationsRepository notificationsRepository,
    INotificationsUnitOfWork unitOfWork,
    ILogger<ProcessPaymentCompletedCommandHandler> logger)
    : IRequestHandler<ProcessPaymentCompletedCommand>
{
    public async Task Handle(
        ProcessPaymentCompletedCommand request,
        CancellationToken cancellationToken)
    {
        var paymentEvent = request.PaymentEvent;

        var notificationId = Guid.NewGuid();
        var notification = Notification.Create(
            notificationId,
            paymentEvent.UserId,
            paymentEvent.BookingId,
            NotificationType.PaymentSuccess,
            "Payment Received",
            $"Your payment of {paymentEvent.Amount:C} for booking {paymentEvent.BookingId} was processed successfully.");

        notificationsRepository.Add(notification);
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
