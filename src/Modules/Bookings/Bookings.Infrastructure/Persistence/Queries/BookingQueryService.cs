using Bookings.Application.DTOs;
using Bookings.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Bookings.Infrastructure.Persistence.Queries;

public class BookingQueryService
{
    private readonly BookingsDbContext _db;

    public BookingQueryService(BookingsDbContext db) => _db = db;

    public async Task<List<BookingListItemDto>> GetUserBookingsAsync(
        Guid userId,
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        return await _db.Bookings
            .AsNoTracking()
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(b => new BookingListItemDto(
                b.Id,
                b.EventId,
                b.Status.ToString(),
                b.TotalAmount,
                b.CreatedAt))
            .ToListAsync(ct);
    }

    public async Task<BookingDetailDto?> GetBookingByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _db.Bookings
            .AsNoTracking()
            .Where(b => b.Id == id)
            .Select(b => new BookingDetailDto(
                b.Id,
                b.UserId,
                b.EventId,
                b.Status.ToString(),
                b.TotalAmount,
                b.ReservedUntil,
                b.CreatedAt,
                b.Items.Select(i => new BookingItemDto(
                    i.Id,
                    i.EventSeatId,
                    i.UnitPrice)).ToList()))
            .FirstOrDefaultAsync(ct);
    }

    public async Task<List<BookingListItemDto>> GetEventBookingsAsync(
        Guid eventId,
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        return await _db.Bookings
            .AsNoTracking()
            .Where(b => b.EventId == eventId)
            .OrderByDescending(b => b.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(b => new BookingListItemDto(
                b.Id,
                b.EventId,
                b.Status.ToString(),
                b.TotalAmount,
                b.CreatedAt))
            .ToListAsync(ct);
    }
}
