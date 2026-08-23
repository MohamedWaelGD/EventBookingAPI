using MediatR;

namespace Venues.Application.Commands.CreateVenue;

public record CreateVenueCommand(
    string Name,
    string Address) : IRequest<CreateVenueResponse>;

public record CreateVenueResponse(Guid Id, string Name, string Address, DateTimeOffset CreatedAt);
