using Venues.Domain.Entities;

namespace Venues.Application.Abstractions;

public interface IVenueRepository
{
    Task<Venue?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<(List<Venue> Items, int TotalCount)> GetPagedAsync(string? search, int page, int pageSize, CancellationToken ct = default);
    void Add(Venue venue);
    void Update(Venue venue);
}
