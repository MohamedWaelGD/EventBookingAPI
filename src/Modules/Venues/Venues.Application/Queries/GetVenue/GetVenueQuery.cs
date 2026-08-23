using MediatR;
using Venues.Application.DTOs;

namespace Venues.Application.Queries.GetVenue;

public record GetVenueQuery(Guid VenueId) : IRequest<VenueDetailDto?>;
