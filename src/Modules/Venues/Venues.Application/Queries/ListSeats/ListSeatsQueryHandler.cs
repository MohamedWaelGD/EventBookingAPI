using MediatR;
using Venues.Application.Abstractions;
using Venues.Application.DTOs;

namespace Venues.Application.Queries.ListSeats;

public class ListSeatsQueryHandler(
    ISeatRepository seatRepository)
    : IRequestHandler<ListSeatsQuery, PagedResult<SeatDto>>
{
    public async Task<PagedResult<SeatDto>> Handle(
        ListSeatsQuery request,
        CancellationToken cancellationToken)
    {
        var (items, totalCount) = await seatRepository.GetPagedByVenueIdAsync(
            request.VenueId, request.Section, request.Category,
            request.Page, request.PageSize, cancellationToken);

        var totalPages = (int)Math.Ceiling((double)totalCount / request.PageSize);

        var dtos = items
            .Select(s => new SeatDto(s.Id, s.VenueId, s.Section, s.Row, s.Number, s.Category, s.CreatedAt))
            .ToList();

        return new PagedResult<SeatDto>(dtos, totalCount, request.Page, request.PageSize, totalPages);
    }
}
