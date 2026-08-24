using Venues.Application.Abstractions;
using Venues.Domain.Entities;
using Venues.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Venues.Infrastructure.Persistence.Repositories;

public class VenueRepository : IVenueRepository
{
    private readonly VenuesDbContext _db;

    public VenueRepository(VenuesDbContext db) => _db = db;

    public async Task<Venue?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _db.Venues.FindAsync(id);
    }

    public async Task<(List<Venue> Items, int TotalCount)> GetPagedAsync(
        string? search, int page, int pageSize, CancellationToken ct = default)
    {
        var query = _db.Venues.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(v =>
                v.Name.ToLower().Contains(term) ||
                v.Address.ToLower().Contains(term));
        }

        query = query.OrderBy(v => v.Name);

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, totalCount);
    }

    public void Add(Venue venue)
    {
        _db.Venues.Add(venue);
    }

    public void Update(Venue venue)
    {
        _db.Venues.Update(venue);
    }
}
