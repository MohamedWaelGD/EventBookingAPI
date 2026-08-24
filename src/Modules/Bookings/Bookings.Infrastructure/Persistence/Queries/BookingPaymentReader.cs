using EventApp.Contracts.Abstractions;
using Bookings.Application.Abstractions;
using Bookings.Domain.Enums;

namespace Bookings.Infrastructure.Persistence.Queries;

public class BookingPaymentReader : IBookingPaymentReader
{
    private readonly IBookingsRepository _bookingsRepository;

    public BookingPaymentReader(IBookingsRepository bookingsRepository)
    {
        _bookingsRepository = bookingsRepository;
    }

    public async Task<BookingPaymentSnapshot?> GetSnapshotAsync(
        Guid bookingId, Guid userId, CancellationToken ct = default)
    {
        var booking = await _bookingsRepository.GetByIdAsync(bookingId, ct);
        if (booking is null || booking.UserId != userId)
            return null;

        return new BookingPaymentSnapshot(
            booking.Id,
            booking.UserId,
            booking.EventId,
            booking.TotalAmount,
            booking.Status.ToString(),
            booking.ReservedUntil,
            booking.CreatedAt.UtcDateTime);
    }
}
