namespace EventApp.Contracts.Modules.Events;

public sealed record EventUpdatedIntegrationEvent : IntegrationEvents.IIntegrationEvent
{
    public Guid MessageId { get; init; } = Guid.NewGuid();
    public Guid EventId { get; init; }
    public Guid? CorrelationId { get; init; }
    public DateTime OccurredOn { get; init; } = DateTime.UtcNow;
}
