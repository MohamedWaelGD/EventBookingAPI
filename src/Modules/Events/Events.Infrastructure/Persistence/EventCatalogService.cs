using EventApp.Contracts.Abstractions;
using Events.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Events.Infrastructure.Persistence;

public class EventCatalogService : IEventCatalog
{
    private readonly EventsDbContext _db;

    public EventCatalogService(EventsDbContext db) => _db = db;

    public async Task<EventCatalogResult?> GetEventAsync(Guid eventId, CancellationToken ct = default)
    {
        var ev = await _db.Events.FindAsync(eventId);
        if (ev is null) return null;

        return new EventCatalogResult(
            ev.Id,
            ev.VenueId,
            ev.Status.ToString(),
            ev.StartsAt,
            ev.BookingClosesAt);
    }
}
