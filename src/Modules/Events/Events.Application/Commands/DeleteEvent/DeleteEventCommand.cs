using MediatR;

namespace Events.Application.Commands.DeleteEvent;

public record DeleteEventCommand(Guid EventId) : IRequest;
