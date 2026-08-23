using MediatR;

namespace Venues.Application.Commands.DeleteSeat;

public record DeleteSeatCommand(
    Guid VenueId,
    Guid SeatId) : IRequest;
