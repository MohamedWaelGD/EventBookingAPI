using Bookings.Application.Abstractions;
using Bookings.Application.DTOs;
using MediatR;

namespace Bookings.Application.Queries.GetMyBookings;

public class GetMyBookingsQueryHandler(
    IBookingsRepository bookingsRepository)
    : IRequestHandler<GetMyBookingsQuery, GetMyBookingsResponse>
{
    public async Task<GetMyBookingsResponse> Handle(
        GetMyBookingsQuery request,
        CancellationToken cancellationToken)
    {
        var bookings = await bookingsRepository.GetByUserIdAsync(
            request.UserId,
            request.Page,
            request.PageSize,
            cancellationToken);

        var items = bookings.Select(b => new BookingListItemDto(
            b.Id,
            b.EventId,
            b.Status.ToString(),
            b.TotalAmount,
            b.CreatedAt)).ToList();

        return new GetMyBookingsResponse(
            items,
            items.Count,
            request.Page,
            request.PageSize);
    }
}
