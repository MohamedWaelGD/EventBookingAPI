using MediatR;
using Venues.Application.Abstractions;
using Venues.Application.DTOs;

namespace Venues.Application.Queries.GetVenue;

public class GetVenueQueryHandler(
    IVenueRepository venueRepository,
    ISeatRepository seatRepository)
    : IRequestHandler<GetVenueQuery, VenueDetailDto?>
{
    public async Task<VenueDetailDto?> Handle(
        GetVenueQuery request,
        CancellationToken cancellationToken)
    {
        var venue = await venueRepository.GetByIdAsync(request.VenueId, cancellationToken);
        if (venue is null) return null;

        var seats = await seatRepository.GetByVenueIdAsync(venue.Id, cancellationToken);

        return new VenueDetailDto(venue.Id, venue.Name, venue.Address, venue.CreatedAt, seats.Count);
    }
}
