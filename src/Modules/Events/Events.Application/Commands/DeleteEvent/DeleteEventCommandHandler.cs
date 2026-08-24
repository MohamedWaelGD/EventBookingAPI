using EventApp.Contracts.Abstractions;
using EventApp.Contracts.Caching;
using EventApp.SharedKernel;
using Events.Application.Abstractions;
using Events.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Events.Application.Commands.DeleteEvent;

public class DeleteEventCommandHandler(
    IEventRepository eventRepository,
    IEventsUnitOfWork unitOfWork,
    IEventInventoryReader inventoryReader,
    IDistributedCache cache,
    ILogger<DeleteEventCommandHandler> logger)
    : IRequestHandler<DeleteEventCommand>
{
    public async Task Handle(
        DeleteEventCommand request,
        CancellationToken cancellationToken)
    {
        var eventEntity = await eventRepository.GetByIdAsync(request.EventId, cancellationToken)
            ?? throw new NotFoundException($"Event {request.EventId} not found.");

        if (eventEntity.Status != EventStatus.Draft)
            throw new InvalidOperationException("Only draft events can be deleted.");

        var hasBookings = await inventoryReader.HasAnyBookingsAsync(request.EventId, cancellationToken);
        if (hasBookings)
            throw new InvalidOperationException("Cannot delete an event that has existing bookings.");

        eventRepository.Delete(eventEntity);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await cache.RemoveAsync(CacheKeys.EventDetail(request.EventId), cancellationToken);
        await cache.RemoveAsync(CacheKeys.Availability(request.EventId), cancellationToken);

        logger.LogInformation("Event {EventId} deleted", request.EventId);
    }
}
