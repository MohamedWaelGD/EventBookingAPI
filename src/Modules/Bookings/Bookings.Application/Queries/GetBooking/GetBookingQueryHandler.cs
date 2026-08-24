using EventApp.SharedKernel;
using Bookings.Application.Abstractions;
using Bookings.Application.DTOs;
using MediatR;

namespace Bookings.Application.Queries.GetBooking;

public class GetBookingQueryHandler(
    IBookingsRepository bookingsRepository)
    : IRequestHandler<GetBookingQuery, BookingDetailDto?>
{
    public async Task<BookingDetailDto?> Handle(
        GetBookingQuery request,
        CancellationToken cancellationToken)
    {
        var booking = await bookingsRepository.GetByIdAsync(request.BookingId, cancellationToken);

        if (booking is null || booking.UserId != request.UserId)
            return null;

        return new BookingDetailDto(
            booking.Id,
            booking.UserId,
            booking.EventId,
            booking.Status.ToString(),
            booking.TotalAmount,
            booking.ReservedUntil,
            booking.CreatedAt,
            booking.Items.Select(i => new BookingItemDto(i.Id, i.EventSeatId, i.UnitPrice)).ToList());
    }
}
