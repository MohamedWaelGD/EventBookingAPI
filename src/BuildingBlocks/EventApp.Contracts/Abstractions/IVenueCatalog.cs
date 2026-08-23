namespace EventApp.Contracts.Abstractions;

public interface IVenueCatalog
{
    Task<VenueCatalogResult?> GetVenueAsync(Guid venueId, CancellationToken ct = default);
}

public record VenueCatalogResult(Guid VenueId, string Name, string Address, IReadOnlyList<VenueSeatSnapshot> Seats);

public record VenueSeatSnapshot(Guid SeatId, string Section, string Row, string Number, string Category);
