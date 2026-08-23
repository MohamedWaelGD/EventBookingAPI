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
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private Payment() { }

    public static Payment Create(Guid id, Guid bookingId, decimal amount, PaymentStatus status, string providerReference, string idempotencyKey)
    {
        var payment = new Payment
        {
            Id = id,
            BookingId = bookingId,
            Amount = amount,
            Status = status,
            ProviderReference = providerReference,
            IdempotencyKey = idempotencyKey,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        return payment;
    }

    public void SetStatus(PaymentStatus status)
    {
        Status = status;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
