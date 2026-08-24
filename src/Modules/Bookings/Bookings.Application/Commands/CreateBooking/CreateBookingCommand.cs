using MediatR;

namespace Bookings.Application.Commands.CreateBooking;

public record CreateBookingCommand(
    Guid UserId,
    Guid EventId,
    IReadOnlyList<Guid> EventSeatIds) : IRequest<CreateBookingResponse>;

public record CreateBookingResponse(
    Guid BookingId,
    Guid EventId,
    string Status,
    decimal TotalAmount,
    DateTimeOffset ReservedUntil,
    DateTimeOffset CreatedAt,
    IReadOnlyList<BookingItemResult> Items);

public record BookingItemResult(
    Guid EventSeatId,
    decimal UnitPrice);
