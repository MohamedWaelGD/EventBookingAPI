using EventApp.Contracts.Abstractions;
using EventApp.Contracts.Caching;
using EventApp.Contracts.Configuration;
using Events.Application.DTOs;
using Events.Application.Queries.SearchPublishedEvents;
using Events.Domain.Enums;
using Events.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Events.Infrastructure.Persistence.Queries;

public class EventSearchService
{
    private readonly EventsDbContext _db;
    private readonly IDistributedCache _cache;
    private readonly RedisOptions _redisOptions;

    public EventSearchService(
        EventsDbContext db,
        IDistributedCache cache,
        IOptions<RedisOptions> redisOptions)
    {
        _db = db;
        _cache = cache;
        _redisOptions = redisOptions.Value;
    }

    public async Task<EventSearchResult> SearchPublishedEventsAsync(
        string? search,
        Guid? venueId,
        DateTimeOffset? startsFrom,
        DateTimeOffset? startsTo,
        string sortBy,
        string sortOrder,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var cacheKey = CacheKeys.EventSearch(search, venueId, startsFrom, startsTo, sortBy, sortOrder, page, pageSize);
        var ttl = TimeSpan.FromSeconds(_redisOptions.EventSearchTtlSeconds);

        var cached = await _cache.GetAsync<EventSearchResult>(cacheKey, ct);
        if (cached is not null)
            return cached;

        var query = _db.Events
            .AsNoTracking()
            .Where(e => e.Status == EventStatus.Published);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(e =>
                e.Name.ToLower().Contains(term) ||
                e.Description.ToLower().Contains(term));
        }

        if (venueId.HasValue)
            query = query.Where(e => e.VenueId == venueId.Value);

        if (startsFrom.HasValue)
            query = query.Where(e => e.StartsAt >= startsFrom.Value);

        if (startsTo.HasValue)
            query = query.Where(e => e.StartsAt <= startsTo.Value);

        query = sortBy.ToLowerInvariant() switch
        {
            "name" => sortOrder.Equals("desc", StringComparison.OrdinalIgnoreCase)
                ? query.OrderByDescending(e => e.Name)
                : query.OrderBy(e => e.Name),
            _ => sortOrder.Equals("desc", StringComparison.OrdinalIgnoreCase)
                ? query.OrderByDescending(e => e.StartsAt)
                : query.OrderBy(e => e.StartsAt)
        };

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(e => new EventListItemDto(
                e.Id,
                e.Name,
                e.StartsAt,
                e.BookingClosesAt,
                e.Status.ToString()))
            .ToListAsync(ct);

        var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);

        var result = new EventSearchResult(items, totalCount, page, pageSize, totalPages);

        await _cache.SetAsync(cacheKey, result, ttl, ct);

        return result;
    }

    public async Task<EventDetailDto?> GetEventDetailAsync(Guid id, CancellationToken ct = default)
    {
        var cacheKey = CacheKeys.EventDetail(id);
        var ttl = TimeSpan.FromSeconds(_redisOptions.EventDetailTtlSeconds);

        var cached = await _cache.GetAsync<EventDetailDto>(cacheKey, ct);
        if (cached is not null)
            return cached;

        var dto = await _db.Events
            .AsNoTracking()
            .Where(e => e.Id == id)
            .Select(e => new EventDetailDto(
                e.Id,
                e.VenueId,
                e.Name,
                e.Description,
                e.StartsAt,
                e.BookingClosesAt,
                e.Status.ToString(),
                e.CreatedAt))
            .FirstOrDefaultAsync(ct);

        if (dto is not null)
            await _cache.SetAsync(cacheKey, dto, ttl, ct);

        return dto;
    }

    public async Task<EventAdminDetailDto?> GetEventAdminDetailAsync(Guid id, CancellationToken ct = default)
    {
        return await _db.Events
            .AsNoTracking()
            .Where(e => e.Id == id)
            .Select(e => new EventAdminDetailDto(
                e.Id,
                e.VenueId,
                e.Name,
                e.Description,
                e.StartsAt,
                e.BookingClosesAt,
                e.Status.ToString(),
                e.CreatedAt,
                e.UpdatedAt))
            .FirstOrDefaultAsync(ct);
    }
}
