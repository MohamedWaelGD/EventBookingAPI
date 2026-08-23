using MediatR;

namespace Venues.Application.Commands.UpdateVenue;

public record UpdateVenueCommand(
    Guid VenueId,
    string Name,
    string Address) : IRequest<UpdateVenueResponse>;

public record UpdateVenueResponse(Guid Id, string Name, string Address, DateTimeOffset CreatedAt);
