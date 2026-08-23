namespace EventApp.Contracts.Modules.Bookings;

public sealed record PaymentCompletedIntegrationEvent : IntegrationEvents.IIntegrationEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public Guid BookingId { get; init; }
    public Guid PaymentId { get; init; }
    public DateTime OccurredOn { get; init; } = DateTime.UtcNow;
}
