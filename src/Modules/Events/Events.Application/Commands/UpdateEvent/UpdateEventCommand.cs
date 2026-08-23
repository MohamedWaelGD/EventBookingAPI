using MediatR;

namespace Events.Application.Commands.UpdateEvent;

public record UpdateEventCommand(
    Guid EventId,
    string Name,
    string Description,
    DateTimeOffset StartsAt,
    DateTimeOffset BookingClosesAt) : IRequest<UpdateEventResponse>;

public record UpdateEventResponse(Guid Id, string Name, string Description, DateTimeOffset StartsAt, DateTimeOffset BookingClosesAt, string Status, DateTimeOffset UpdatedAt);
