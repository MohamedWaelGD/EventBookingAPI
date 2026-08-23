using Bookings.Application.Abstractions;
using Bookings.Domain.Entities;
using Bookings.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Bookings.Infrastructure.Persistence.Repositories;

public class BookingEventSeatRepository : IBookingEventSeatRepository
{
    private readonly BookingsDbContext _db;

    public BookingEventSeatRepository(BookingsDbContext db) => _db = db;

    public async Task<EventSeat?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _db.EventSeats.FindAsync(id);
    }

    public async Task<List<EventSeat>> GetByEventIdAsync(Guid eventId, CancellationToken ct = default)
    {
        return await _db.EventSeats
            .Where(es => es.EventId == eventId)
            .ToListAsync(ct);
    }

    public void AddRange(IEnumerable<EventSeat> eventSeats)
    {
        _db.EventSeats.AddRange(eventSeats);
    }

    public void RemoveRange(IEnumerable<EventSeat> eventSeats)
    {
        _db.EventSeats.RemoveRange(eventSeats);
    }
}

public class BookingsUnitOfWork : IBookingsUnitOfWork
{
    private readonly BookingsDbContext _db;

    public BookingsUnitOfWork(BookingsDbContext db) => _db = db;

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _db.SaveChangesAsync(cancellationToken);
    }
}
