using EventApp.Contracts.Abstractions;
using EventApp.Contracts.Caching;
using EventApp.Contracts.Configuration;
using Bookings.Application.Abstractions;
using Bookings.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Options;

namespace Bookings.Application.Queries.GetAvailableSeats;

public class GetAvailableSeatsQueryHandler(
    IBookingEventSeatRepository eventSeatRepository,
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

        var availableSeats = seats
            .Where(s => s.Status == EventSeatStatus.Available)
            .ToList();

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
