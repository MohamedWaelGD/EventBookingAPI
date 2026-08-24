namespace EventApp.Contracts.Abstractions;

public interface IBookingPaymentReader
{
    Task<BookingPaymentSnapshot?> GetSnapshotAsync(Guid bookingId, Guid userId, CancellationToken ct = default);
}

public sealed record BookingPaymentSnapshot(
    Guid BookingId,
    Guid UserId,
    Guid EventId,
    decimal TotalAmount,
    string Status,
    DateTimeOffset? ReservedUntil,
    DateTime CreatedAt);
