using EventApp.Contracts.Abstractions;
using Bookings.Application.Abstractions;

namespace Bookings.Infrastructure.Persistence.Queries;

public class BookingPaymentClaimer : IBookingPaymentClaimer
{
    private readonly IBookingsRepository _bookingsRepository;
    private readonly IBookingsUnitOfWork _unitOfWork;

    public BookingPaymentClaimer(
        IBookingsRepository bookingsRepository,
        IBookingsUnitOfWork unitOfWork)
    {
        _bookingsRepository = bookingsRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<BookingPaymentClaimResult> ClaimPaymentProcessingAsync(
        Guid bookingId, Guid userId, CancellationToken ct = default)
    {
        var booking = await _bookingsRepository.GetByIdAsync(bookingId, ct);
        if (booking is null || booking.UserId != userId)
        {
            return new BookingPaymentClaimResult(
                false, bookingId, Guid.Empty, 0m, "Booking not found or not owned by user.");
        }

        try
        {
            booking.ClaimPaymentProcessing();
            await _unitOfWork.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            return new BookingPaymentClaimResult(
                false, bookingId, booking.EventId, booking.TotalAmount, ex.Message);
        }

        return new BookingPaymentClaimResult(
            true, bookingId, booking.EventId, booking.TotalAmount, null);
    }
}
