using Bookings.Application.Abstractions;
using Bookings.Domain.Entities;
using Bookings.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Bookings.Infrastructure.Persistence.Repositories;

public class BookingsRepository : IBookingsRepository
{
    private readonly BookingsDbContext _db;

    public BookingsRepository(BookingsDbContext db) => _db = db;

    public async Task<Booking?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _db.Bookings
            .Include(b => b.Items)
            .FirstOrDefaultAsync(b => b.Id == id, ct);
    }

    public async Task<Booking?> GetActiveByUserAndEventAsync(
        Guid userId, Guid eventId, CancellationToken ct = default)
    {
        return await _db.Bookings
            .Include(b => b.Items)
            .FirstOrDefaultAsync(
                b => b.UserId == userId
                     && b.EventId == eventId
                     && b.Status == Domain.Enums.BookingStatus.Pending
                     && b.ReservedUntil != null
                     && b.ReservedUntil > DateTimeOffset.UtcNow,
                ct);
    }

    public async Task<List<Booking>> GetByUserIdAsync(
        Guid userId, int page, int pageSize, CancellationToken ct = default)
    {
        return await _db.Bookings
            .Include(b => b.Items)
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
    }

    public async Task<List<Booking>> GetExpiredPendingBySeatIdsAsync(
        Guid eventId, IReadOnlyList<Guid> seatIds, DateTimeOffset utcNow, CancellationToken ct = default)
    {
        return await _db.Bookings
            .Include(b => b.Items)
            .Where(b => b.EventId == eventId
                        && b.Status == Domain.Enums.BookingStatus.Pending
                        && b.ReservedUntil != null
                        && b.ReservedUntil <= utcNow
                        && b.Items.Any(i => seatIds.Contains(i.EventSeatId)))
            .ToListAsync(ct);
    }

    public async Task<List<Booking>> GetExpiredPendingByEventAsync(
        Guid eventId, DateTimeOffset utcNow, CancellationToken ct = default)
    {
        return await _db.Bookings
            .Include(b => b.Items)
            .Where(b => b.EventId == eventId
                        && b.Status == Domain.Enums.BookingStatus.Pending
                        && b.ReservedUntil != null
                        && b.ReservedUntil <= utcNow)
            .ToListAsync(ct);
    }

    public async Task<List<Guid>> GetDistinctEventIdsWithExpiredPendingAsync(
        DateTimeOffset utcNow, CancellationToken ct = default)
    {
        return await _db.Bookings
            .Where(b => b.Status == Domain.Enums.BookingStatus.Pending
                        && b.ReservedUntil != null
                        && b.ReservedUntil <= utcNow)
            .Select(b => b.EventId)
            .Distinct()
            .ToListAsync(ct);
    }

    public void Add(Booking booking)
    {
        _db.Bookings.Add(booking);
    }
}
