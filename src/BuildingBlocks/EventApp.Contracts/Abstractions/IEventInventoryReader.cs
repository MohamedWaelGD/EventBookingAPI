namespace EventApp.Contracts.Abstractions;

public interface IEventInventoryReader
{
    Task<bool> HasAnyBookingsAsync(Guid eventId, CancellationToken ct = default);
    Task<IReadOnlyList<EventSeatReadModel>> GetSeatsAsync(Guid eventId, CancellationToken ct = default);
}

public record EventSeatReadModel(Guid EventSeatId, Guid SeatId, decimal Price, string Status);
