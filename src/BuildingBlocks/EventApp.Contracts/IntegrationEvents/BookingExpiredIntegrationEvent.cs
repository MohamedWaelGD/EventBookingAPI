namespace EventApp.Contracts.Modules.Bookings;

public sealed record BookingExpiredIntegrationEvent : Contracts.IntegrationEvents.IIntegrationEvent
{
    public Guid BookingId { get; init; }
    public Guid EventId { get; init; }
    public DateTime OccurredOn { get; init; } = DateTime.UtcNow;
}
