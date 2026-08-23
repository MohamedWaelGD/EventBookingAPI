using EventApp.SharedKernel;
using MediatR;
using Microsoft.Extensions.Logging;
using Venues.Application.Abstractions;

namespace Venues.Application.Commands.DeleteSeat;

public class DeleteSeatCommandHandler(
    ISeatRepository seatRepository,
    IVenuesUnitOfWork unitOfWork,
    ILogger<DeleteSeatCommandHandler> logger)
    : IRequestHandler<DeleteSeatCommand>
{
    public async Task Handle(
        DeleteSeatCommand request,
        CancellationToken cancellationToken)
    {
        var seat = await seatRepository.GetByIdAsync(request.SeatId, cancellationToken)
            ?? throw new NotFoundException($"Seat {request.SeatId} not found.");

        if (seat.VenueId != request.VenueId)
            throw new NotFoundException($"Seat {request.SeatId} does not belong to venue {request.VenueId}.");

        seatRepository.Remove(seat);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Seat {SeatId} deleted from venue {VenueId}", seat.Id, seat.VenueId);
    }
}
