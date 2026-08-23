using EventApp.Contracts.Abstractions;
using Venues.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Venues.Infrastructure.Persistence;

public class VenueCatalogService : IVenueCatalog
{
    private readonly VenuesDbContext _db;

    public VenueCatalogService(VenuesDbContext db) => _db = db;

    public async Task<VenueCatalogResult?> GetVenueAsync(Guid venueId, CancellationToken ct = default)
    {
        var venue = await _db.Venues.FindAsync(venueId);
        if (venue is null) return null;

        var seats = await _db.Seats
            .Where(s => s.VenueId == venueId)
            .Select(s => new VenueSeatSnapshot(s.Id, s.Section, s.Row, s.Number, s.Category))
            .ToListAsync(ct);

        return new VenueCatalogResult(venue.Id, venue.Name, venue.Address, seats);
    }
}
