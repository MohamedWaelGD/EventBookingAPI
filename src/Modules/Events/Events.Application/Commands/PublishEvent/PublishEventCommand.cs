using MediatR;

namespace Events.Application.Commands.PublishEvent;

public record PublishEventCommand(Guid EventId) : IRequest<PublishEventResponse>;

public record PublishEventResponse(Guid Id, string Status, DateTimeOffset UpdatedAt);
