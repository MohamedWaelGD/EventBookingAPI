using MediatR;
using Venues.Application.DTOs;

namespace Venues.Application.Queries.ListVenues;

public record ListVenuesQuery(
    string? Search = null,
    int Page = 1,
    int PageSize = 20) : IRequest<PagedResult<VenueDto>>;
