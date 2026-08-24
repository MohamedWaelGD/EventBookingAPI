using EventApp.Contracts.Messaging;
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
    IMessagePublisher messagePublisher,
    ILogger<ProcessBookingCreatedCommandHandler> logger)
    : IRequestHandler<ProcessBookingCreatedCommand>
{
    public async Task Handle(
        ProcessBookingCreatedCommand request,
        CancellationToken cancellationToken)
    {
        var bookingEvent = request.BookingEvent;

        var idempotencyKey = $"booking-{bookingEvent.BookingId}";
        var existing = await paymentsRepository.GetByIdempotencyKeyAsync(idempotencyKey, cancellationToken);
        if (existing is not null)
        {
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
        await unitOfWork.SaveChangesAsync(cancellationToken);

        payment.SetStatus(PaymentStatus.Succeeded);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Simulated payment {PaymentId} succeeded for booking {BookingId}, amount {Amount}",
            paymentId,
            bookingEvent.BookingId,
            bookingEvent.TotalAmount);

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

        try
        {
            await messagePublisher.PublishAsync(paymentCompletedEvent, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "Failed to publish PaymentCompleted for {BookingId}. Payment was persisted.",
                bookingEvent.BookingId);
        }
    }
}
