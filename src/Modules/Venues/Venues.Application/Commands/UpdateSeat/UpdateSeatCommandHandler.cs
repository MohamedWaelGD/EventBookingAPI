using EventApp.SharedKernel;
using MediatR;
using Microsoft.Extensions.Logging;
using Venues.Application.Abstractions;

namespace Venues.Application.Commands.UpdateSeat;

public class UpdateSeatCommandHandler(
    ISeatRepository seatRepository,
    IVenuesUnitOfWork unitOfWork,
    ILogger<UpdateSeatCommandHandler> logger)
    : IRequestHandler<UpdateSeatCommand, UpdateSeatResponse>
{
    public async Task<UpdateSeatResponse> Handle(
        UpdateSeatCommand request,
        CancellationToken cancellationToken)
    {
        var seat = await seatRepository.GetByIdAsync(request.SeatId, cancellationToken)
            ?? throw new NotFoundException($"Seat {request.SeatId} not found.");

        if (seat.VenueId != request.VenueId)
            throw new NotFoundException($"Seat {request.SeatId} does not belong to venue {request.VenueId}.");

        seat.UpdateDetails(request.Section, request.Row, request.Number, request.Category);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Seat {SeatId} updated in venue {VenueId}", seat.Id, seat.VenueId);

        return new UpdateSeatResponse(seat.Id, seat.VenueId, seat.Section, seat.Row, seat.Number, seat.Category);
    }
}
