namespace EventApp.Contracts.Modules.Events;

public sealed record EventUpdatedIntegrationEvent : Contracts.IntegrationEvents.IIntegrationEvent
{
    public Guid EventId { get; init; }
    public DateTime OccurredOn { get; init; } = DateTime.UtcNow;
}
