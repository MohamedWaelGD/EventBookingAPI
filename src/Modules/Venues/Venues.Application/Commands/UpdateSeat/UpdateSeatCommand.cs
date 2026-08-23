using MediatR;

namespace Venues.Application.Commands.UpdateSeat;

public record UpdateSeatCommand(
    Guid VenueId,
    Guid SeatId,
    string Section,
    string Row,
    string Number,
    string Category) : IRequest<UpdateSeatResponse>;

public record UpdateSeatResponse(Guid Id, Guid VenueId, string Section, string Row, string Number, string Category);
