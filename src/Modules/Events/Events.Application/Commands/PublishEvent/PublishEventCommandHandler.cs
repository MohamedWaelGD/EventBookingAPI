using EventApp.Contracts.Abstractions;
using EventApp.SharedKernel;
using Events.Application.Abstractions;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Events.Application.Commands.PublishEvent;

public class PublishEventCommandHandler(
    IEventRepository eventRepository,
    IEventsUnitOfWork unitOfWork,
    IEventInventoryReader inventoryReader,
    ILogger<PublishEventCommandHandler> logger)
    : IRequestHandler<PublishEventCommand, PublishEventResponse>
{
    public async Task<PublishEventResponse> Handle(
        PublishEventCommand request,
        CancellationToken cancellationToken)
    {
        var eventEntity = await eventRepository.GetByIdAsync(request.EventId, cancellationToken)
            ?? throw new NotFoundException($"Event {request.EventId} not found.");

        var seats = await inventoryReader.GetSeatsAsync(request.EventId, cancellationToken);
        if (seats.Count == 0)
            throw new InvalidOperationException("Cannot publish an event with no seats configured.");

        eventEntity.Publish();
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Event {EventId} published", eventEntity.Id);

        return new PublishEventResponse(eventEntity.Id, eventEntity.Status.ToString(), eventEntity.UpdatedAt);
    }
}
