using Bookings.Domain.Entities;
using Bookings.Domain.Enums;
using Bookings.Infrastructure.Persistence;
using EventApp.Contracts.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Bookings.Infrastructure.Persistence;

public class EventInventoryReader : IEventInventoryReader
{
    private readonly BookingsDbContext _db;

    public EventInventoryReader(BookingsDbContext db) => _db = db;

    public async Task<bool> HasAnyBookingsAsync(Guid eventId, CancellationToken ct = default)
    {
        return await _db.Bookings.AnyAsync(b => b.EventId == eventId, ct);
    }

    public async Task<IReadOnlyList<EventSeatReadModel>> GetSeatsAsync(Guid eventId, CancellationToken ct = default)
    {
        return await _db.EventSeats
            .Where(es => es.EventId == eventId)
            .Select(es => new EventSeatReadModel(es.Id, es.SeatId, es.Price, es.Status.ToString()))
            .ToListAsync(ct);
    }
}
