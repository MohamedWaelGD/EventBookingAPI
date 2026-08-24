using Venues.Domain.Entities;

namespace Venues.Application.Abstractions;

public interface ISeatRepository
{
    Task<Seat?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<List<Seat>> GetByVenueIdAsync(Guid venueId, CancellationToken ct = default);
    Task<(List<Seat> Items, int TotalCount)> GetPagedByVenueIdAsync(Guid venueId, string? section, string? category, int page, int pageSize, CancellationToken ct = default);
    Task<List<Seat>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken ct = default);
    Task<bool> AnyAsync(Guid venueId, CancellationToken ct = default);
    void AddRange(IEnumerable<Seat> seats);
    void Update(Seat seat);
    void Remove(Seat seat);
}
