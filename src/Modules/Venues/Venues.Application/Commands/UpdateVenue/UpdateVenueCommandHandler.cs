using EventApp.SharedKernel;
using MediatR;
using Microsoft.Extensions.Logging;
using Venues.Application.Abstractions;
using Venues.Domain.Entities;

namespace Venues.Application.Commands.UpdateVenue;

public class UpdateVenueCommandHandler(
    IVenueRepository venueRepository,
    IVenuesUnitOfWork unitOfWork,
    ILogger<UpdateVenueCommandHandler> logger)
    : IRequestHandler<UpdateVenueCommand, UpdateVenueResponse>
{
    public async Task<UpdateVenueResponse> Handle(
        UpdateVenueCommand request,
        CancellationToken cancellationToken)
    {
        var venue = await venueRepository.GetByIdAsync(request.VenueId, cancellationToken)
            ?? throw new NotFoundException($"Venue {request.VenueId} not found.");

        venue.UpdateDetails(request.Name, request.Address);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Venue {VenueId} updated: {VenueName}", venue.Id, venue.Name);

        return new UpdateVenueResponse(venue.Id, venue.Name, venue.Address, venue.CreatedAt);
    }
}
