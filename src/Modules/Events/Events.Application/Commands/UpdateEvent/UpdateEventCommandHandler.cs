using EventApp.SharedKernel;
using Events.Application.Abstractions;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Events.Application.Commands.UpdateEvent;

public class UpdateEventCommandHandler(
    IEventRepository eventRepository,
    IEventsUnitOfWork unitOfWork,
    ILogger<UpdateEventCommandHandler> logger)
    : IRequestHandler<UpdateEventCommand, UpdateEventResponse>
{
    public async Task<UpdateEventResponse> Handle(
        UpdateEventCommand request,
        CancellationToken cancellationToken)
    {
        var eventEntity = await eventRepository.GetByIdAsync(request.EventId, cancellationToken)
            ?? throw new NotFoundException($"Event {request.EventId} not found.");

        eventEntity.UpdateDetails(request.Name, request.Description, request.StartsAt, request.BookingClosesAt);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Event {EventId} updated", eventEntity.Id);

        return new UpdateEventResponse(
            eventEntity.Id,
            eventEntity.Name,
            eventEntity.Description,
            eventEntity.StartsAt,
            eventEntity.BookingClosesAt,
            eventEntity.Status.ToString(),
            eventEntity.UpdatedAt);
    }
}
