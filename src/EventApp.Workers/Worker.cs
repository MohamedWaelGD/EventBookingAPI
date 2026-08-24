using System.Text.Json;
using EventApp.Contracts.Abstractions;
using EventApp.Contracts.Caching;
using EventApp.Contracts.Configuration;
using EventApp.Contracts.Messaging;
using EventApp.Contracts.Modules.Bookings;
using Bookings.Application.Abstractions;
using Bookings.Domain.Entities;
using Bookings.Domain.Enums;
using Microsoft.Extensions.Options;

namespace EventApp.Workers;

public class ExpirationWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<BookingOptions> bookingOptions,
    ILogger<ExpirationWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(bookingOptions.Value.ExpirationIntervalSeconds);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessExpiredBookingsAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error processing expired bookings");
            }

            await Task.Delay(interval, stoppingToken);
        }
    }

    private async Task ProcessExpiredBookingsAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var bookingsRepository = scope.ServiceProvider.GetRequiredService<IBookingsRepository>();
        var eventSeatRepository = scope.ServiceProvider.GetRequiredService<IBookingEventSeatRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IBookingsUnitOfWork>();
        var outboxRepository = scope.ServiceProvider.GetRequiredService<IOutboxMessageRepository>();
        var seatHoldStore = scope.ServiceProvider.GetRequiredService<ISeatHoldStore>();
        var cache = scope.ServiceProvider.GetRequiredService<IDistributedCache>();

        var now = DateTimeOffset.UtcNow;

        var allExpired = await GetAllExpiredPendingAsync(bookingsRepository, now, ct);

        if (allExpired.Count == 0)
            return;

        logger.LogInformation("Found {Count} expired pending bookings to process", allExpired.Count);

        var affectedEvents = new HashSet<Guid>();

        foreach (var booking in allExpired)
        {
            booking.ExpirePending(now);

            if (booking.Status != BookingStatus.Expired)
                continue;

            var seatIds = booking.Items.Select(i => i.EventSeatId).ToList();
            var seats = await eventSeatRepository.GetByEventIdAndSeatIdsAsync(
                booking.EventId, seatIds, ct);

            foreach (var seat in seats)
            {
                seat.Release();
            }

            var holdSeatIds = booking.Items.Select(i => i.EventSeatId).ToList();
            await seatHoldStore.ReleaseAllHoldAsync(
                booking.EventId, holdSeatIds, booking.Id, ct);

            var bookingExpiredEvent = new BookingExpiredIntegrationEvent
            {
                BookingId = booking.Id,
                EventId = booking.EventId,
                UserId = booking.UserId,
                OccurredOn = DateTime.UtcNow,
                CorrelationId = null
            };

            var outboxMessage = OutboxMessage.Create(
                id: Guid.NewGuid(),
                eventType: typeof(BookingExpiredIntegrationEvent).FullName!,
                routingKey: QueueNames.NotificationSend,
                payload: JsonSerializer.Serialize(bookingExpiredEvent),
                messageId: bookingExpiredEvent.MessageId,
                correlationId: bookingExpiredEvent.CorrelationId,
                occurredAt: DateTime.UtcNow);

            outboxRepository.Add(outboxMessage);

            affectedEvents.Add(booking.EventId);

            logger.LogInformation(
                "Booking {BookingId} expired and {SeatCount} seats released",
                booking.Id,
                booking.Items.Count);
        }

        await unitOfWork.SaveChangesAsync(ct);

        foreach (var eventId in affectedEvents)
        {
            await cache.RemoveAsync(CacheKeys.Availability(eventId), ct);
        }
    }

    private static async Task<List<Bookings.Domain.Entities.Booking>> GetAllExpiredPendingAsync(
        IBookingsRepository bookingsRepository,
        DateTimeOffset now,
        CancellationToken ct)
    {
        var events = await bookingsRepository.GetDistinctEventIdsWithExpiredPendingAsync(now, ct);
        var result = new List<Bookings.Domain.Entities.Booking>();

        foreach (var eventId in events)
        {
            var expired = await bookingsRepository.GetExpiredPendingByEventAsync(eventId, now, ct);
            result.AddRange(expired);
        }

        return result;
    }
}
