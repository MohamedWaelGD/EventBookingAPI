using EventApp.SharedKernel;
using MediatR;
using Microsoft.Extensions.Logging;
using Venues.Application.Abstractions;
using Venues.Domain.Entities;

namespace Venues.Application.Commands.AddSeats;

public class AddSeatsCommandHandler(
    IVenueRepository venueRepository,
    ISeatRepository seatRepository,
    IVenuesUnitOfWork unitOfWork,
    ILogger<AddSeatsCommandHandler> logger)
    : IRequestHandler<AddSeatsCommand, AddSeatsResponse>
{
    public async Task<AddSeatsResponse> Handle(
        AddSeatsCommand request,
        CancellationToken cancellationToken)
    {
        var venue = await venueRepository.GetByIdAsync(request.VenueId, cancellationToken)
            ?? throw new NotFoundException($"Venue {request.VenueId} not found.");

        var seats = request.Seats
            .Select(s => Seat.Create(Guid.NewGuid(), venue.Id, s.Section, s.Row, s.Number, s.Category))
            .ToList();

        seatRepository.AddRange(seats);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Added {Count} seats to venue {VenueId}",
            seats.Count,
            venue.Id);

        return new AddSeatsResponse(seats.Count);
    }
}
