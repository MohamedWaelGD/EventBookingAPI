using EventApp.Contracts.Abstractions;
using EventApp.SharedKernel;
using Events.Application.Abstractions;
using Events.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Events.Application.Commands.CreateEvent;

public class CreateEventCommandHandler(
    IEventRepository eventRepository,
    IEventsUnitOfWork unitOfWork,
    IVenueCatalog venueCatalog,
    ILogger<CreateEventCommandHandler> logger)
    : IRequestHandler<CreateEventCommand, CreateEventResponse>
{
    public async Task<CreateEventResponse> Handle(
        CreateEventCommand request,
        CancellationToken cancellationToken)
    {
        var venue = await venueCatalog.GetVenueAsync(request.VenueId, cancellationToken)
            ?? throw new NotFoundException($"Venue {request.VenueId} not found.");

        var eventEntity = Domain.Entities.Event.Create(
            Guid.NewGuid(),
            request.VenueId,
            request.Name,
            request.Description,
            request.StartsAt,
            request.BookingClosesAt,
            EventStatus.Draft);

        eventRepository.Add(eventEntity);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Event {EventId} created as draft for venue {VenueId}",
            eventEntity.Id,
            eventEntity.VenueId);

        return new CreateEventResponse(
            eventEntity.Id,
            eventEntity.VenueId,
            eventEntity.Name,
            eventEntity.Description,
            eventEntity.StartsAt,
            eventEntity.BookingClosesAt,
            eventEntity.Status.ToString(),
            eventEntity.CreatedAt);
    }
}
