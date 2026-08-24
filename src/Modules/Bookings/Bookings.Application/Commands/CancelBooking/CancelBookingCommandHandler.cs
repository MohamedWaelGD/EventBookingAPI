using EventApp.Contracts.Abstractions;
using EventApp.Contracts.Caching;
using EventApp.SharedKernel;
using Bookings.Application.Abstractions;
using Bookings.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Bookings.Application.Commands.CancelBooking;

public class CancelBookingCommandHandler(
    IBookingsRepository bookingsRepository,
    IBookingEventSeatRepository eventSeatRepository,
    IBookingsUnitOfWork unitOfWork,
    IDateTimeClock clock,
    IDistributedCache cache,
    ISeatHoldStore seatHoldStore,
    ILogger<CancelBookingCommandHandler> logger)
    : IRequestHandler<CancelBookingCommand, CancelBookingResponse>
{
    public async Task<CancelBookingResponse> Handle(
        CancelBookingCommand request,
        CancellationToken cancellationToken)
    {
        var booking = await bookingsRepository.GetByIdAsync(request.BookingId, cancellationToken)
            ?? throw new NotFoundException($"Booking {request.BookingId} not found.");

        if (booking.UserId != request.UserId)
            throw new ConflictException("You can only cancel your own bookings.");

        var now = clock.UtcNow;
        var seatIds = booking.Items.Select(i => i.EventSeatId).ToList();

        if (booking.Status == BookingStatus.Pending
            && booking.ReservedUntil.HasValue
            && booking.ReservedUntil.Value > now)
        {
            booking.SetStatus(BookingStatus.Cancelled);

            var seats = await eventSeatRepository.GetByEventIdAndSeatIdsAsync(
                booking.EventId, seatIds, cancellationToken);

            foreach (var seat in seats)
            {
                seat.Release();
            }
        }
        else if (booking.Status == BookingStatus.Pending
                 && booking.ReservedUntil.HasValue
                 && booking.ReservedUntil.Value <= now)
        {
            booking.SetStatus(BookingStatus.Expired);

            var seats = await eventSeatRepository.GetByEventIdAndSeatIdsAsync(
                booking.EventId, seatIds, cancellationToken);

            foreach (var seat in seats)
            {
                seat.Release();
            }
        }
        else
        {
            throw new ConflictException(
                $"Booking {request.BookingId} cannot be cancelled from status {booking.Status}.");
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        await seatHoldStore.ReleaseAllHoldAsync(
            booking.EventId, seatIds, booking.Id, cancellationToken);

        await cache.RemoveAsync(CacheKeys.Availability(booking.EventId), cancellationToken);

        logger.LogInformation(
            "Booking {BookingId} cancelled by user {UserId}",
            booking.Id,
            request.UserId);

        return new CancelBookingResponse(
            booking.Id,
            booking.Status.ToString(),
            booking.UpdatedAt);
    }
}
