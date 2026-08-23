namespace Bookings.Application.DTOs;

public record BookingListItemDto(
    Guid Id,
    Guid EventId,
    string Status,
    decimal TotalAmount,
    DateTimeOffset CreatedAt);

public record BookingDetailDto(
    Guid Id,
    Guid UserId,
    Guid EventId,
    string Status,
    decimal TotalAmount,
    DateTimeOffset? ReservedUntil,
    DateTimeOffset CreatedAt,
    List<BookingItemDto> Items);

public record BookingItemDto(
    Guid Id,
    Guid EventSeatId,
    decimal UnitPrice);
