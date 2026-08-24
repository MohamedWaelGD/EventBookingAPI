namespace EventApp.Contracts.Modules.Payments;

public sealed record PaymentFailedIntegrationEvent : IntegrationEvents.IIntegrationEvent
{
    public Guid MessageId { get; init; } = Guid.NewGuid();
    public Guid EventId { get; init; }
    public Guid? CorrelationId { get; init; }
    public Guid BookingId { get; init; }
    public Guid UserId { get; init; }
    public Guid PaymentId { get; init; }
    public decimal Amount { get; init; }
    public string ProviderReference { get; init; } = string.Empty;
    public string Reason { get; init; } = string.Empty;
    public DateTime OccurredOn { get; init; } = DateTime.UtcNow;
}
