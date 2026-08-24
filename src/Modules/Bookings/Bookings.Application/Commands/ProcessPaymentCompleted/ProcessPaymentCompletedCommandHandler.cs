using EventApp.Contracts.Messaging;
using EventApp.Contracts.Modules.Payments;
using Bookings.Application.Abstractions;
using Bookings.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Bookings.Application.Commands.ProcessPaymentCompleted;

public class ProcessPaymentCompletedCommandHandler(
    IBookingsRepository bookingsRepository,
    IBookingEventSeatRepository eventSeatRepository,
    IBookingsUnitOfWork unitOfWork,
    IOutboxMessageRepository outboxRepository,
    IInboxMessageRepository inboxRepository,
    ILogger<ProcessPaymentCompletedCommandHandler> logger)
    : IRequestHandler<ProcessPaymentCompletedCommand>
{
    private const string ConsumerName = "BookingsPaymentResultConsumer";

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

        var booking = await bookingsRepository.GetByIdAsync(paymentEvent.BookingId, cancellationToken);
        if (booking is null)
        {
            logger.LogWarning(
                "Booking {BookingId} not found when processing payment confirmation",
                paymentEvent.BookingId);
            return;
        }

        if (booking.Status != BookingStatus.PaymentProcessing)
        {
            logger.LogWarning(
                "Booking {BookingId} is not in PaymentProcessing status (status: {Status}), skipping confirmation",
                booking.Id,
                booking.Status);
            return;
        }

        booking.ConfirmFromPayment();

        var eventSeats = await eventSeatRepository
            .GetByEventIdAsync(booking.EventId, cancellationToken);

        var bookingSeatIds = booking.Items.Select(i => i.EventSeatId).ToHashSet();
        var seatsToBook = eventSeats.Where(es => bookingSeatIds.Contains(es.Id)).ToList();

        foreach (var seat in seatsToBook)
        {
            seat.SetStatus(Domain.Enums.EventSeatStatus.Booked);
        }

        var inboxMessage = Domain.Entities.InboxMessage.Create(
            Guid.NewGuid(),
            ConsumerName,
            paymentEvent.MessageId,
            typeof(PaymentCompletedIntegrationEvent).FullName!,
            DateTime.UtcNow);
        inboxMessage.MarkProcessed();
        inboxRepository.Add(inboxMessage);

        var occurredOn = DateTime.UtcNow;
        var notificationEvent = new PaymentCompletedIntegrationEvent
        {
            EventId = paymentEvent.EventId,
            BookingId = paymentEvent.BookingId,
            UserId = paymentEvent.UserId,
            PaymentId = paymentEvent.PaymentId,
            Amount = paymentEvent.Amount,
            ProviderReference = paymentEvent.ProviderReference,
            OccurredOn = occurredOn,
            CorrelationId = paymentEvent.CorrelationId
        };

        var outboxMessage = Domain.Entities.OutboxMessage.Create(
            id: Guid.NewGuid(),
            eventType: typeof(PaymentCompletedIntegrationEvent).FullName!,
            routingKey: QueueNames.NotificationSend,
            payload: System.Text.Json.JsonSerializer.Serialize(notificationEvent),
            messageId: notificationEvent.MessageId,
            correlationId: notificationEvent.CorrelationId,
            occurredAt: occurredOn);

        outboxRepository.Add(outboxMessage);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Booking {BookingId} confirmed after payment {PaymentId}, seats marked as Booked",
            booking.Id,
            paymentEvent.PaymentId);
    }
}
