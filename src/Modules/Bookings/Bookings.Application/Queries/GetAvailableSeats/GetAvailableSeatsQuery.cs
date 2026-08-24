using MediatR;

namespace Bookings.Application.Queries.GetAvailableSeats;

public record GetAvailableSeatsQuery(
    Guid EventId) : IRequest<GetAvailableSeatsResponse>;

public record GetAvailableSeatsResponse(
    Guid EventId,
    int TotalSeats,
    int AvailableSeats,
    IReadOnlyList<AvailableSeatDto> Seats);

public record AvailableSeatDto(
    Guid EventSeatId,
    Guid SeatId,
    decimal Price,
    string Status);
