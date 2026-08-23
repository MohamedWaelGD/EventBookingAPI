using MediatR;
using Venues.Application.DTOs;

namespace Venues.Application.Queries.ListSeats;

public record ListSeatsQuery(
    Guid VenueId,
    string? Section = null,
    string? Category = null,
    int Page = 1,
    int PageSize = 100) : IRequest<PagedResult<SeatDto>>;
