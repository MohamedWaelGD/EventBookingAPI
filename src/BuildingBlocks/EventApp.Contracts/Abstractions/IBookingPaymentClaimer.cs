namespace EventApp.Contracts.Abstractions;

public interface IBookingPaymentClaimer
{
    Task<BookingPaymentClaimResult> ClaimPaymentProcessingAsync(
        Guid bookingId, Guid userId, CancellationToken ct = default);
}

public sealed record BookingPaymentClaimResult(
    bool Success,
    Guid BookingId,
    Guid EventId,
    decimal TotalAmount,
    string? ErrorReason);
