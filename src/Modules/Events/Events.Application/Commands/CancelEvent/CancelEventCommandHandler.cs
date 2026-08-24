using EventApp.Contracts.Abstractions;
using EventApp.Contracts.Caching;
using EventApp.SharedKernel;
using Events.Application.Abstractions;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Events.Application.Commands.CancelEvent;

public class CancelEventCommandHandler(
    IEventRepository eventRepository,
    IEventsUnitOfWork unitOfWork,
    IDistributedCache cache,
    ILogger<CancelEventCommandHandler> logger)
    : IRequestHandler<CancelEventCommand, CancelEventResponse>
{
    public async Task<CancelEventResponse> Handle(
        CancelEventCommand request,
        CancellationToken cancellationToken)
    {
        var eventEntity = await eventRepository.GetByIdAsync(request.EventId, cancellationToken)
            ?? throw new NotFoundException($"Event {request.EventId} not found.");

        eventEntity.Cancel();
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await cache.RemoveAsync(CacheKeys.EventDetail(request.EventId), cancellationToken);
        await cache.RemoveAsync(CacheKeys.Availability(request.EventId), cancellationToken);

        logger.LogInformation("Event {EventId} cancelled", eventEntity.Id);

        return new CancelEventResponse(eventEntity.Id, eventEntity.Status.ToString(), eventEntity.UpdatedAt);
    }
}
