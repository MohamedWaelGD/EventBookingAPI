using Bookings.Application.DTOs;
using MediatR;

namespace Bookings.Application.Queries.GetBooking;

public record GetBookingQuery(
    Guid UserId,
    Guid BookingId) : IRequest<BookingDetailDto?>;
