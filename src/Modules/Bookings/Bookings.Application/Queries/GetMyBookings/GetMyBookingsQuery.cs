using Bookings.Application.DTOs;
using MediatR;

namespace Bookings.Application.Queries.GetMyBookings;

public record GetMyBookingsQuery(
    Guid UserId,
    int Page = 1,
    int PageSize = 20) : IRequest<GetMyBookingsResponse>;

public record GetMyBookingsResponse(
    IReadOnlyList<BookingListItemDto> Items,
    int TotalCount,
    int Page,
    int PageSize);
