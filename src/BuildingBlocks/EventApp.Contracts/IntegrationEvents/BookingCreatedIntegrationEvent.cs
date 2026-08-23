namespace EventApp.Contracts.Modules.Bookings;

public sealed record BookingCreatedIntegrationEvent : Contracts.IntegrationEvents.IIntegrationEvent
{
    public Guid EventId { get; init; }
    public Guid UserId { get; init; }
    public Guid BookingId { get; init; }
    public DateTime OccurredOn { get; init; } = DateTime.UtcNow;
}
