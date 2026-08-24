using System.Text.Json;
using EventApp.Contracts.Abstractions;
using EventApp.Contracts.Messaging;
using EventApp.Contracts.Modules.Payments;
using EventApp.SharedKernel;
using MediatR;
using Microsoft.Extensions.Logging;
using Payments.Application.Abstractions;
using Payments.Domain.Entities;
using Payments.Domain.Enums;

namespace Payments.Application.Commands.CreatePayment;

public class CreatePaymentCommandHandler(
    IPaymentsRepository paymentsRepository,
    IPaymentsUnitOfWork unitOfWork,
    Payments.Application.Abstractions.IOutboxMessageRepository outboxRepository,
    IMockPaymentProvider mockPaymentProvider,
    IBookingPaymentReader bookingPaymentReader,
    IBookingPaymentClaimer bookingPaymentClaimer,
    ILogger<CreatePaymentCommandHandler> logger)
    : IRequestHandler<CreatePaymentCommand, CreatePaymentResponse>
{
    public async Task<CreatePaymentResponse> Handle(
        CreatePaymentCommand request,
        CancellationToken cancellationToken)
    {
        var existingPayment = await paymentsRepository
            .GetByIdempotencyKeyAsync(request.IdempotencyKey, cancellationToken);

        if (existingPayment is not null)
        {
            var existingSnapshot = await bookingPaymentReader
                .GetSnapshotAsync(existingPayment.BookingId, request.UserId, cancellationToken);

            if (existingSnapshot is null || existingSnapshot.UserId != request.UserId)
            {
                logger.LogWarning(
                    "Payment idempotent replay rejected: key {IdempotencyKey} belongs to booking {BookingId}, not user {UserId}",
                    request.IdempotencyKey,
                    existingPayment.BookingId,
                    request.UserId);
                throw new NotFoundException(
                    $"Payment with key '{request.IdempotencyKey}' not found or not accessible by user {request.UserId}.");
            }

            logger.LogInformation(
                "Payment idempotent replay for key {IdempotencyKey}, returning existing {PaymentId}",
                request.IdempotencyKey,
                existingPayment.Id);

            return new CreatePaymentResponse(
                existingPayment.Id,
                existingPayment.BookingId,
                existingPayment.Amount,
                existingPayment.Status.ToString(),
                existingPayment.ProviderReference,
                existingPayment.FailureReason,
                IsReplayed: true);
        }

        var claimResult = await bookingPaymentClaimer
            .ClaimPaymentProcessingAsync(request.BookingId, request.UserId, cancellationToken);

        if (!claimResult.Success)
        {
            if (claimResult.ErrorReason?.Contains("not found", StringComparison.OrdinalIgnoreCase) == true)
                throw new NotFoundException(claimResult.ErrorReason);
            throw new ConflictException(claimResult.ErrorReason ?? "Cannot process payment for this booking.");
        }

        var paymentId = Guid.NewGuid();
        var providerRequest = new MockPaymentRequest(
            paymentId,
            claimResult.BookingId,
            claimResult.TotalAmount,
            request.Outcome);

        var providerResult = await mockPaymentProvider.ProcessAsync(providerRequest, cancellationToken);

        var payment = providerResult.Success
            ? Payment.Create(paymentId, claimResult.BookingId, claimResult.TotalAmount,
                PaymentStatus.Succeeded, providerResult.ProviderReference, request.IdempotencyKey)
            : Payment.Create(paymentId, claimResult.BookingId, claimResult.TotalAmount,
                PaymentStatus.Failed, providerResult.ProviderReference, request.IdempotencyKey,
                providerResult.FailureReason);

        paymentsRepository.Add(payment);

        var occurredOn = DateTime.UtcNow;
        var correlationId = Guid.NewGuid();

        if (providerResult.Success)
        {
            var completedEvent = new PaymentCompletedIntegrationEvent
            {
                EventId = claimResult.EventId,
                BookingId = claimResult.BookingId,
                UserId = request.UserId,
                PaymentId = paymentId,
                Amount = claimResult.TotalAmount,
                ProviderReference = providerResult.ProviderReference,
                OccurredOn = occurredOn,
                CorrelationId = correlationId
            };

            var outboxMessage = OutboxMessage.Create(
                id: Guid.NewGuid(),
                eventType: typeof(PaymentCompletedIntegrationEvent).FullName!,
                routingKey: QueueNames.PaymentResult,
                payload: JsonSerializer.Serialize(completedEvent),
                messageId: completedEvent.MessageId,
                correlationId: correlationId,
                occurredAt: occurredOn);

            outboxRepository.Add(outboxMessage);
        }
        else
        {
            var failedEvent = new PaymentFailedIntegrationEvent
            {
                EventId = claimResult.EventId,
                BookingId = claimResult.BookingId,
                UserId = request.UserId,
                PaymentId = paymentId,
                Amount = claimResult.TotalAmount,
                ProviderReference = providerResult.ProviderReference,
                Reason = providerResult.FailureReason ?? "Payment failed",
                OccurredOn = occurredOn,
                CorrelationId = correlationId
            };

            var outboxMessage = OutboxMessage.Create(
                id: Guid.NewGuid(),
                eventType: typeof(PaymentFailedIntegrationEvent).FullName!,
                routingKey: QueueNames.NotificationSend,
                payload: JsonSerializer.Serialize(failedEvent),
                messageId: failedEvent.MessageId,
                correlationId: correlationId,
                occurredAt: occurredOn);

            outboxRepository.Add(outboxMessage);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Payment {PaymentId} {Status} for booking {BookingId}, amount {Amount}",
            paymentId,
            payment.Status,
            claimResult.BookingId,
            claimResult.TotalAmount);

        return new CreatePaymentResponse(
            paymentId,
            claimResult.BookingId,
            claimResult.TotalAmount,
            payment.Status.ToString(),
            providerResult.ProviderReference,
            providerResult.FailureReason,
            IsReplayed: false);
    }
}
