using EventApp.Contracts.Abstractions;
using EventApp.Contracts.Caching;
using EventApp.SharedKernel;
using Bookings.Application.Abstractions;
using Bookings.Domain.Entities;
using Bookings.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Bookings.Application.Commands.ProvisionInventory;

public class ProvisionInventoryCommandHandler(
    IBookingEventSeatRepository eventSeatRepository,
    IBookingsUnitOfWork unitOfWork,
    IEventCatalog eventCatalog,
    IVenueCatalog venueCatalog,
    IEventInventoryReader inventoryReader,
    IDistributedCache cache,
    ILogger<ProvisionInventoryCommandHandler> logger)
    : IRequestHandler<ProvisionInventoryCommand, ProvisionInventoryResponse>
{
    public async Task<ProvisionInventoryResponse> Handle(
        ProvisionInventoryCommand request,
        CancellationToken cancellationToken)
    {
        var eventInfo = await eventCatalog.GetEventAsync(request.EventId, cancellationToken)
            ?? throw new NotFoundException($"Event {request.EventId} not found.");

        if (eventInfo.Status != "Draft")
            throw new InvalidOperationException("Inventory can only be provisioned for draft events.");

        var venue = await venueCatalog.GetVenueAsync(request.VenueId, cancellationToken)
            ?? throw new NotFoundException($"Venue {request.VenueId} not found.");

        var venueSeatIds = venue.Seats.Select(s => s.SeatId).ToHashSet();

        var invalidSeats = request.Seats.Where(s => !venueSeatIds.Contains(s.SeatId)).ToList();
        if (invalidSeats.Count > 0)
            throw new InvalidOperationException(
                $"The following seats do not belong to venue {request.VenueId}: {string.Join(", ", invalidSeats.Select(s => s.SeatId))}.");

        if (request.Seats.Count != venue.Seats.Count)
            throw new InvalidOperationException(
                $"Expected exactly {venue.Seats.Count} seats for venue {request.VenueId}, but received {request.Seats.Count}.");

        var existingSeats = await inventoryReader.GetSeatsAsync(request.EventId, cancellationToken);
        if (existingSeats.Count > 0)
            throw new InvalidOperationException("Event already has inventory. Clear existing inventory before re-provisioning.");

        var eventSeats = request.Seats
            .Select(s => EventSeat.Create(Guid.NewGuid(), request.EventId, s.SeatId, s.Price, EventSeatStatus.Available))
            .ToList();

        eventSeatRepository.AddRange(eventSeats);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await cache.RemoveAsync(CacheKeys.Availability(request.EventId), cancellationToken);

        logger.LogInformation(
            "Provisioned {Count} seats for event {EventId}",
            eventSeats.Count,
            request.EventId);

        return new ProvisionInventoryResponse(eventSeats.Count);
    }
}
