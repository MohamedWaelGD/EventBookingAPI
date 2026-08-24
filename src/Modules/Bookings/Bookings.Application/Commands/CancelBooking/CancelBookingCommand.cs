using MediatR;

namespace Bookings.Application.Commands.CancelBooking;

public record CancelBookingCommand(
    Guid UserId,
    Guid BookingId) : IRequest<CancelBookingResponse>;

public record CancelBookingResponse(
    Guid BookingId,
    string Status,
    DateTimeOffset UpdatedAt);
