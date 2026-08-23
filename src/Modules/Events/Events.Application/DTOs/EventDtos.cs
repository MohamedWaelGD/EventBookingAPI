namespace Events.Application.DTOs;

public record EventListItemDto(
    Guid Id,
    string Name,
    DateTimeOffset StartsAt,
    DateTimeOffset BookingClosesAt,
    string Status);

public record EventDetailDto(
    Guid Id,
    Guid VenueId,
    string Name,
    string Description,
    DateTimeOffset StartsAt,
    DateTimeOffset BookingClosesAt,
    string Status,
    DateTimeOffset CreatedAt);

public record EventAdminDetailDto(
    Guid Id,
    Guid VenueId,
    string Name,
    string Description,
    DateTimeOffset StartsAt,
    DateTimeOffset BookingClosesAt,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
