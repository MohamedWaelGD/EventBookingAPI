using MediatR;

namespace Venues.Application.Commands.AddSeats;

public record AddSeatsCommand(
    Guid VenueId,
    IReadOnlyList<SeatInput> Seats) : IRequest<AddSeatsResponse>;

public record SeatInput(string Section, string Row, string Number, string Category);

public record AddSeatsResponse(int SeatsAdded);
