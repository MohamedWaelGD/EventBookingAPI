using EventApp.Contracts.Messaging;
using EventApp.Contracts.Modules.Bookings;
using EventApp.Contracts.Modules.Payments;
using MediatR;
using Microsoft.Extensions.Logging;
using Payments.Application.Abstractions;
using Payments.Domain.Entities;
using Payments.Domain.Enums;

namespace Payments.Application.Commands.ProcessBookingCreated;

public class ProcessBookingCreatedCommandHandler(
    IPaymentsRepository paymentsRepository,
    IPaymentsUnitOfWork unitOfWork,
    IOutboxMessageRepository outboxRepository,
    IInboxMessageRepository inboxRepository,
    ILogger<ProcessBookingCreatedCommandHandler> logger)
    : IRequestHandler<ProcessBookingCreatedCommand>
{
    private const string ConsumerName = "PaymentsConsumer";

    public async Task Handle(
        ProcessBookingCreatedCommand request,
        CancellationToken cancellationToken)
    {
        var bookingEvent = request.BookingEvent;

        var existingInbox = await inboxRepository.GetByConsumerAndMessageIdAsync(
            ConsumerName, bookingEvent.MessageId, cancellationToken);

        if (existingInbox is not null)
        {
            logger.LogInformation(
                "Duplicate BookingCreated for booking {BookingId} (MessageId {MessageId}) already processed",
                bookingEvent.BookingId,
                bookingEvent.MessageId);
            return;
        }

        var idempotencyKey = $"booking-{bookingEvent.BookingId}";
        var existing = await paymentsRepository.GetByIdempotencyKeyAsync(idempotencyKey, cancellationToken);
        if (existing is not null)
        {
            var inboxMessage = InboxMessage.Create(
                Guid.NewGuid(),
                ConsumerName,
                bookingEvent.MessageId,
                typeof(BookingCreatedIntegrationEvent).FullName!,
                DateTime.UtcNow);
            inboxMessage.MarkProcessed();
            inboxRepository.Add(inboxMessage);

            await unitOfWork.SaveChangesAsync(cancellationToken);

            logger.LogInformation(
                "Payment for booking {BookingId} already processed with idempotency key {IdempotencyKey}",
                bookingEvent.BookingId,
                idempotencyKey);
            return;
        }

        var paymentId = Guid.NewGuid();
        var providerRef = $"SIM-{paymentId.ToString("N")[..8].ToUpperInvariant()}";

        var payment = Payment.Create(
            paymentId,
            bookingEvent.BookingId,
            bookingEvent.TotalAmount,
            PaymentStatus.Pending,
            providerRef,
            idempotencyKey);

        paymentsRepository.Add(payment);

        var paymentCompletedEvent = new PaymentCompletedIntegrationEvent
        {
            EventId = bookingEvent.EventId,
            BookingId = bookingEvent.BookingId,
            UserId = bookingEvent.UserId,
            PaymentId = paymentId,
            Amount = bookingEvent.TotalAmount,
            OccurredOn = DateTime.UtcNow,
            CorrelationId = bookingEvent.CorrelationId
        };

        var outboxMessage = OutboxMessage.Create(
            id: Guid.NewGuid(),
            eventType: typeof(PaymentCompletedIntegrationEvent).FullName!,
            routingKey: QueueNames.NotificationSend,
            payload: System.Text.Json.JsonSerializer.Serialize(paymentCompletedEvent),
            messageId: paymentCompletedEvent.MessageId,
            correlationId: paymentCompletedEvent.CorrelationId,
            occurredAt: DateTime.UtcNow);

        outboxRepository.Add(outboxMessage);

        var inboxMessage2 = InboxMessage.Create(
            Guid.NewGuid(),
            ConsumerName,
            bookingEvent.MessageId,
            typeof(BookingCreatedIntegrationEvent).FullName!,
            DateTime.UtcNow);
        inboxMessage2.MarkProcessed();
        inboxRepository.Add(inboxMessage2);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        payment.SetStatus(PaymentStatus.Succeeded);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Simulated payment {PaymentId} succeeded for booking {BookingId}, amount {Amount}",
            paymentId,
            bookingEvent.BookingId,
            bookingEvent.TotalAmount);
    }
}
