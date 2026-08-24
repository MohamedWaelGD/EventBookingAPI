namespace EventApp.Contracts.IntegrationEvents;

public interface IIntegrationEvent
{
    Guid MessageId { get; }
    Guid EventId { get; }
    Guid? CorrelationId { get; }
    DateTime OccurredOn { get; }
}
