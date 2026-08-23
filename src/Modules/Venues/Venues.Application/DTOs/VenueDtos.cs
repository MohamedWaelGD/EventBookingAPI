namespace Venues.Application.DTOs;

public record VenueDto(Guid Id, string Name, string Address, DateTimeOffset CreatedAt);

public record SeatDto(Guid Id, Guid VenueId, string Section, string Row, string Number, string Category, DateTimeOffset CreatedAt);

public record VenueDetailDto(Guid Id, string Name, string Address, DateTimeOffset CreatedAt, int SeatCount);

public record PagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages);
