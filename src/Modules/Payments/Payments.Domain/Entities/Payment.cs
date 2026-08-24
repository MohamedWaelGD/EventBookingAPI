using EventApp.SharedKernel;
using Payments.Domain.Enums;

namespace Payments.Domain.Entities;

public class Payment : AggregateRoot
{
    public Guid BookingId { get; private set; }
    public decimal Amount { get; private set; }
    public PaymentStatus Status { get; private set; }
    public string ProviderReference { get; private set; } = string.Empty;
    public string IdempotencyKey { get; private set; } = string.Empty;
    public string? FailureReason { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private Payment() { }

    public static Payment Create(
        Guid id,
        Guid bookingId,
        decimal amount,
        PaymentStatus status,
        string providerReference,
        string idempotencyKey,
        string? failureReason = null)
    {
        var payment = new Payment
        {
            Id = id,
            BookingId = bookingId,
            Amount = amount,
            Status = status,
            ProviderReference = providerReference,
            IdempotencyKey = idempotencyKey,
            FailureReason = failureReason,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        return payment;
    }

    public void MarkSucceeded()
    {
        if (Status != PaymentStatus.Pending)
            throw new ConflictException($"Payment {Id} cannot be marked as succeeded from status {Status}.");
        Status = PaymentStatus.Succeeded;
        FailureReason = null;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void MarkFailed(string reason)
    {
        if (Status != PaymentStatus.Pending)
            throw new ConflictException($"Payment {Id} cannot be marked as failed from status {Status}.");
        Status = PaymentStatus.Failed;
        FailureReason = reason;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void MarkRejected(string reason)
    {
        if (Status != PaymentStatus.Pending)
            throw new ConflictException($"Payment {Id} cannot be marked as rejected from status {Status}.");
        Status = PaymentStatus.Rejected;
        FailureReason = reason;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void SetStatus(PaymentStatus status)
    {
        Status = status;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
