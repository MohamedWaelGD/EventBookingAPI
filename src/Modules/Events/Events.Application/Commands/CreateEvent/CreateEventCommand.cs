using MediatR;

namespace Events.Application.Commands.CreateEvent;

public record CreateEventCommand(
    Guid VenueId,
    string Name,
    string Description,
    DateTimeOffset StartsAt,
    DateTimeOffset BookingClosesAt) : IRequest<CreateEventResponse>;

public record CreateEventResponse(Guid Id, Guid VenueId, string Name, string Description, DateTimeOffset StartsAt, DateTimeOffset BookingClosesAt, string Status, DateTimeOffset CreatedAt);
