namespace EventApp.Contracts.Modules.Bookings;

public sealed record BookingExpiredIntegrationEvent : IntegrationEvents.IIntegrationEvent
{
    public Guid MessageId { get; init; } = Guid.NewGuid();
    public Guid BookingId { get; init; }
    public Guid EventId { get; init; }
    public Guid UserId { get; init; }
    public Guid? CorrelationId { get; init; }
    public DateTime OccurredOn { get; init; } = DateTime.UtcNow;
}
