using Bookings.Domain.Entities;

namespace Bookings.Application.Abstractions;

public interface IBookingEventSeatRepository
{
    Task<EventSeat?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<List<EventSeat>> GetByEventIdAsync(Guid eventId, CancellationToken ct = default);
    void AddRange(IEnumerable<EventSeat> eventSeats);
    void RemoveRange(IEnumerable<EventSeat> eventSeats);
}

public interface IBookingsUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
