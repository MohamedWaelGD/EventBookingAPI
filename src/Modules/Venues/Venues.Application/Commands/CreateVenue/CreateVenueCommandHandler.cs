using MediatR;
using Microsoft.Extensions.Logging;
using Venues.Application.Abstractions;
using Venues.Domain.Entities;

namespace Venues.Application.Commands.CreateVenue;

public class CreateVenueCommandHandler(
    IVenueRepository venueRepository,
    IVenuesUnitOfWork unitOfWork,
    ILogger<CreateVenueCommandHandler> logger)
    : IRequestHandler<CreateVenueCommand, CreateVenueResponse>
{
    public async Task<CreateVenueResponse> Handle(
        CreateVenueCommand request,
        CancellationToken cancellationToken)
    {
        var venue = Venue.Create(Guid.NewGuid(), request.Name, request.Address);

        venueRepository.Add(venue);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Venue {VenueId} created: {VenueName}", venue.Id, venue.Name);

        return new CreateVenueResponse(venue.Id, venue.Name, venue.Address, venue.CreatedAt);
    }
}
