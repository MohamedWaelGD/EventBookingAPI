namespace EventApp.Contracts.Modules.Bookings;

public sealed record BookingCreatedIntegrationEvent : IntegrationEvents.IIntegrationEvent
{
    public Guid MessageId { get; init; } = Guid.NewGuid();
    public Guid EventId { get; init; }
    public Guid? CorrelationId { get; init; }
    public Guid UserId { get; init; }
    public Guid BookingId { get; init; }
    public decimal TotalAmount { get; init; }
    public DateTime ReservationExpiresAt { get; init; }
    public DateTime OccurredOn { get; init; } = DateTime.UtcNow;
}
