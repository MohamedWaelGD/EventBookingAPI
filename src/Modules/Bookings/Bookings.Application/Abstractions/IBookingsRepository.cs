using Bookings.Domain.Entities;

namespace Bookings.Application.Abstractions;

public interface IBookingsRepository
{
    Task<Booking?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Booking?> GetActiveByUserAndEventAsync(Guid userId, Guid eventId, CancellationToken ct = default);
    Task<List<Booking>> GetByUserIdAsync(Guid userId, int page, int pageSize, CancellationToken ct = default);
    Task<List<Booking>> GetExpiredPendingBySeatIdsAsync(Guid eventId, IReadOnlyList<Guid> seatIds, DateTimeOffset utcNow, CancellationToken ct = default);
    Task<List<Booking>> GetExpiredPendingByEventAsync(Guid eventId, DateTimeOffset utcNow, CancellationToken ct = default);
    Task<List<Guid>> GetDistinctEventIdsWithExpiredPendingAsync(DateTimeOffset utcNow, CancellationToken ct = default);
    void Add(Booking booking);
}
