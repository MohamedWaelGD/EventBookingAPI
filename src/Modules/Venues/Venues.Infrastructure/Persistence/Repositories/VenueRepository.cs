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

public class SeatRepository : ISeatRepository
{
    private readonly VenuesDbContext _db;

    public SeatRepository(VenuesDbContext db) => _db = db;

    public async Task<Seat?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _db.Seats.FindAsync(id);
    }

    public async Task<List<Seat>> GetByVenueIdAsync(Guid venueId, CancellationToken ct = default)
    {
        return await _db.Seats
            .Where(s => s.VenueId == venueId)
            .ToListAsync(ct);
    }

    public async Task<(List<Seat> Items, int TotalCount)> GetPagedByVenueIdAsync(
        Guid venueId, string? section, string? category,
        int page, int pageSize, CancellationToken ct = default)
    {
        var query = _db.Seats.Where(s => s.VenueId == venueId);

        if (!string.IsNullOrWhiteSpace(section))
        {
            var term = section.Trim().ToLowerInvariant();
            query = query.Where(s => s.Section.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            var term = category.Trim().ToLowerInvariant();
            query = query.Where(s => s.Category.ToLower().Contains(term));
        }

        query = query.OrderBy(s => s.Section).ThenBy(s => s.Row).ThenBy(s => s.Number);

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, totalCount);
    }

    public async Task<List<Seat>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken ct = default)
    {
        return await _db.Seats
            .Where(s => ids.Contains(s.Id))
            .ToListAsync(ct);
    }

    public async Task<bool> AnyAsync(Guid venueId, CancellationToken ct = default)
    {
        return await _db.Seats.AnyAsync(s => s.VenueId == venueId, ct);
    }

    public void AddRange(IEnumerable<Seat> seats)
    {
        _db.Seats.AddRange(seats);
    }

    public void Update(Seat seat)
    {
        _db.Seats.Update(seat);
    }

    public void Remove(Seat seat)
    {
        _db.Seats.Remove(seat);
    }
}
