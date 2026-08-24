using System.Diagnostics;
using EventApp.Contracts.Abstractions;
using EventApp.Contracts.Caching;
using EventApp.Contracts.Configuration;
using EventApp.Contracts.Modules.Bookings;
using EventApp.Contracts.Messaging;
using EventApp.SharedKernel;
using Bookings.Application.Abstractions;
using Bookings.Domain.Entities;
using Bookings.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Bookings.Application.Commands.CreateBooking;

public class CreateBookingCommandHandler(
    IBookingEventSeatRepository eventSeatRepository,
    IBookingsRepository bookingsRepository,
    IBookingsUnitOfWork unitOfWork,
    IEventCatalog eventCatalog,
    IOutboxMessageRepository outboxRepository,
    IOptions<BookingOptions> bookingOptions,
    IOptions<RedisOptions> redisOptions,
    IDistributedCache cache,
    ISeatHoldStore seatHoldStore,
    ILogger<CreateBookingCommandHandler> logger)
    : IRequestHandler<CreateBookingCommand, CreateBookingResponse>
{
    public async Task<CreateBookingResponse> Handle(
        CreateBookingCommand request,
        CancellationToken cancellationToken)
    {
        var eventInfo = await eventCatalog.GetEventAsync(request.EventId, cancellationToken)
            ?? throw new NotFoundException($"Event {request.EventId} not found.");

        if (eventInfo.Status != "Published")
            throw new ConflictException("Bookings can only be made for published events.");

        var now = DateTimeOffset.UtcNow;

        if (eventInfo.BookingClosesAt <= now)
            throw new ConflictException("Booking deadline has passed for this event.");

        if (eventInfo.StartsAt <= now)
            throw new ConflictException("This event has already started.");

        var requestedSeats = await eventSeatRepository
            .GetByEventIdAndSeatIdsAsync(request.EventId, request.EventSeatIds, cancellationToken);

        if (requestedSeats.Count != request.EventSeatIds.Count)
        {
            var foundSeatIds = requestedSeats.Select(s => s.SeatId).ToHashSet();
            var missingIds = request.EventSeatIds.Where(id => !foundSeatIds.Contains(id)).ToList();
            throw new NotFoundException($"Seats not found: {string.Join(", ", missingIds)}.");
        }

        var holdTtl = TimeSpan.FromSeconds(redisOptions.Value.BookingHoldTtlSeconds);
        var bookingId = Guid.NewGuid();

        var holdResult = await seatHoldStore.TryAcquireMultipleHoldAsync(
            request.EventId, request.EventSeatIds, bookingId, holdTtl, cancellationToken);

        if (!holdResult.Success)
        {
            logger.LogWarning(
                "Booking {BookingId} rejected: seats already held {HeldSeatIds}",
                bookingId,
                string.Join(", ", holdResult.AlreadyHeldSeatIds));

            throw new ConflictException(
                "One or more seats are temporarily held by another request.",
                new Dictionary<string, object?>
                {
                    ["alreadyHeldSeatIds"] = holdResult.AlreadyHeldSeatIds
                });
        }

        try
        {
            var expiredBookings = await bookingsRepository.GetExpiredPendingBySeatIdsAsync(
                request.EventId, request.EventSeatIds, now, cancellationToken);

            foreach (var expired in expiredBookings)
            {
                expired.ExpirePending(now);

                var expiredSeatIds = expired.Items
                    .Select(i => i.EventSeatId)
                    .ToHashSet();

                foreach (var seat in requestedSeats.Where(s => expiredSeatIds.Contains(s.Id)))
                {
                    seat.Release();
                }
            }

            var unavailableSeats = requestedSeats
                .Where(s => s.Status != EventSeatStatus.Available)
                .Select(s => s.SeatId)
                .ToList();

            if (unavailableSeats.Count > 0)
            {
                throw new ConflictException(
                    "One or more seats are not available.",
                    new Dictionary<string, object?>
                    {
                        ["unavailableSeatIds"] = unavailableSeats
                    });
            }

            var reservationUntil = now.AddMinutes(bookingOptions.Value.ReservationDurationMinutes);

            var booking = Booking.Create(bookingId, request.UserId, request.EventId, BookingStatus.Pending);
            booking.SetReservedUntil(reservationUntil);

            foreach (var seat in requestedSeats)
            {
                seat.Reserve();
                booking.AddItem(
                    BookingItem.Create(Guid.NewGuid(), booking.Id, seat.Id, seat.Price));
            }

            bookingsRepository.Add(booking);

            var bookingEvent = new BookingCreatedIntegrationEvent
            {
                EventId = request.EventId,
                UserId = request.UserId,
                BookingId = booking.Id,
                TotalAmount = booking.TotalAmount,
                ReservationExpiresAt = reservationUntil.UtcDateTime,
                OccurredOn = DateTime.UtcNow,
                CorrelationId = TryGetCorrelationId()
            };

            var outboxMessage = OutboxMessage.Create(
                id: Guid.NewGuid(),
                eventType: typeof(BookingCreatedIntegrationEvent).FullName!,
                routingKey: QueueNames.PaymentProcess,
                payload: System.Text.Json.JsonSerializer.Serialize(bookingEvent),
                messageId: bookingEvent.MessageId,
                correlationId: bookingEvent.CorrelationId,
                occurredAt: DateTime.UtcNow);

            outboxRepository.Add(outboxMessage);

            await unitOfWork.SaveChangesAsync(cancellationToken);

            await cache.RemoveAsync(CacheKeys.Availability(request.EventId), cancellationToken);

            logger.LogInformation(
                "Booking {BookingId} created for user {UserId} with {SeatCount} seats, expires at {ReservedUntil}",
                booking.Id,
                request.UserId,
                requestedSeats.Count,
                reservationUntil);

            return new CreateBookingResponse(
                booking.Id,
                booking.EventId,
                booking.Status.ToString(),
                booking.TotalAmount,
                reservationUntil,
                booking.CreatedAt,
                booking.Items.Select(i => new BookingItemResult(i.EventSeatId, i.UnitPrice)).ToList());
        }
        catch (Exception)
        {
            await seatHoldStore.ReleaseAllHoldAsync(
                request.EventId, request.EventSeatIds, bookingId, cancellationToken);
            throw;
        }
    }

    private static Guid? TryGetCorrelationId()
    {
        var activityId = Activity.Current?.Id;
        if (Guid.TryParse(activityId, out var correlationId))
            return correlationId;
        return null;
    }
}
