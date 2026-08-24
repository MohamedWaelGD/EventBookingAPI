namespace EventApp.Contracts.Abstractions;

public interface IEventCatalog
{
    Task<EventCatalogResult?> GetEventAsync(Guid eventId, CancellationToken ct = default);
}

public record EventCatalogResult(
    Guid EventId,
    Guid VenueId,
    string Status,
    DateTimeOffset StartsAt,
    DateTimeOffset BookingClosesAt);
