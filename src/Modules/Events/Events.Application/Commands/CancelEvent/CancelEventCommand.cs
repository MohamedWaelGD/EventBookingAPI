using MediatR;

namespace Events.Application.Commands.CancelEvent;

public record CancelEventCommand(Guid EventId) : IRequest<CancelEventResponse>;

public record CancelEventResponse(Guid Id, string Status, DateTimeOffset UpdatedAt);
