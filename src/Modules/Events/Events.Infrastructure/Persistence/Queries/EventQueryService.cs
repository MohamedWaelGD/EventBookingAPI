using Events.Application.DTOs;
using Events.Domain.Enums;
using Events.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Events.Infrastructure.Persistence.Queries;

public class EventQueryService
{
    private readonly EventsDbContext _db;

    public EventQueryService(EventsDbContext db) => _db = db;

    public async Task<List<EventListItemDto>> GetPublishedEventsAsync(
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        return await _db.Events
            .AsNoTracking()
            .Where(e => e.Status == EventStatus.Published)
            .OrderBy(e => e.StartsAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(e => new EventListItemDto(
                e.Id,
                e.Name,
                e.StartsAt,
                e.BookingClosesAt,
                e.Status.ToString()))
            .ToListAsync(ct);
    }

    public async Task<EventDetailDto?> GetEventByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _db.Events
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
    }
}
