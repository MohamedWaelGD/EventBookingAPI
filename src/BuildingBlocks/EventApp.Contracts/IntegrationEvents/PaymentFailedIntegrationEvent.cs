namespace EventApp.Contracts.Modules.Bookings;

public sealed record PaymentFailedIntegrationEvent : IntegrationEvents.IIntegrationEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public Guid BookingId { get; init; }
    public string Reason { get; init; } = string.Empty;
    public DateTime OccurredOn { get; init; } = DateTime.UtcNow;
}
