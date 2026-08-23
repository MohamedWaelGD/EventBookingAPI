using MediatR;
using Venues.Application.Abstractions;
using Venues.Application.DTOs;

namespace Venues.Application.Queries.ListVenues;

public class ListVenuesQueryHandler(
    IVenueRepository venueRepository)
    : IRequestHandler<ListVenuesQuery, PagedResult<VenueDto>>
{
    public async Task<PagedResult<VenueDto>> Handle(
        ListVenuesQuery request,
        CancellationToken cancellationToken)
    {
        var (items, totalCount) = await venueRepository.GetPagedAsync(
            request.Search, request.Page, request.PageSize, cancellationToken);

        var totalPages = (int)Math.Ceiling((double)totalCount / request.PageSize);

        var dtos = items
            .Select(v => new VenueDto(v.Id, v.Name, v.Address, v.CreatedAt))
            .ToList();

        return new PagedResult<VenueDto>(dtos, totalCount, request.Page, request.PageSize, totalPages);
    }
}
