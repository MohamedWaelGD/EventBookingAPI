using EventApp.Contracts.Abstractions;
using EventApp.Contracts.Caching;
using EventApp.Contracts.Configuration;
using EventApp.SharedKernel;
using Bookings.Application.Abstractions;
using Bookings.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Options;

namespace Bookings.Application.Queries.GetAvailableSeats;

public class GetAvailableSeatsQueryHandler(
    IBookingEventSeatRepository eventSeatRepository,
    IBookingsRepository bookingsRepository,
    IDateTimeClock clock,
    IDistributedCache cache,
    IOptions<RedisOptions> redisOptions)
    : IRequestHandler<GetAvailableSeatsQuery, GetAvailableSeatsResponse>
{
    public async Task<GetAvailableSeatsResponse> Handle(
        GetAvailableSeatsQuery request,
        CancellationToken cancellationToken)
    {
        var cacheKey = CacheKeys.Availability(request.EventId);
        var ttl = TimeSpan.FromSeconds(redisOptions.Value.AvailabilityTtlSeconds);

        var cached = await cache.GetAsync<GetAvailableSeatsResponse>(cacheKey, cancellationToken);
        if (cached is not null)
            return cached;

        var seats = await eventSeatRepository.GetByEventIdAsync(request.EventId, cancellationToken);

        var now = clock.UtcNow;

        var availableSeats = seats
            .Where(s => s.Status == EventSeatStatus.Available
                || s.Status == EventSeatStatus.Reserved)
            .ToList();

        if (availableSeats.Any(s => s.Status == EventSeatStatus.Reserved))
        {
            var reservedSeatIds = availableSeats
                .Where(s => s.Status == EventSeatStatus.Reserved)
                .Select(s => s.Id)
                .ToList();

            var expiredBookings = await bookingsRepository.GetExpiredPendingBySeatIdsAsync(
                request.EventId, reservedSeatIds, now, cancellationToken);

            var expiredSeatIds = expiredBookings
                .SelectMany(b => b.Items)
                .Select(i => i.EventSeatId)
                .ToHashSet();

            availableSeats = availableSeats
                .Where(s => s.Status == EventSeatStatus.Available || expiredSeatIds.Contains(s.Id))
                .ToList();
        }

        var response = new GetAvailableSeatsResponse(
            request.EventId,
            seats.Count,
            availableSeats.Count,
            availableSeats.Select(s => new AvailableSeatDto(
                s.Id,
                s.SeatId,
                s.Price,
                s.Status.ToString())).ToList());

        await cache.SetAsync(cacheKey, response, ttl, cancellationToken);

        return response;
    }
}
