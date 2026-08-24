using EventApp.Contracts.IntegrationEvents;

namespace EventApp.Contracts.Messaging;

public interface IMessagePublisher
{
    Task PublishAsync<T>(T message, CancellationToken ct = default)
        where T : class, IIntegrationEvent;
}
