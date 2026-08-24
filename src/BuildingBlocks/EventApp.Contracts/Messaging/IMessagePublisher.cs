using EventApp.Contracts.IntegrationEvents;

namespace EventApp.Contracts.Messaging;

public interface IMessagePublisher
{
    Task PublishAsync<T>(T message, CancellationToken ct = default)
        where T : class, IIntegrationEvent;

    Task PublishDirectAsync(
        string routingKey,
        string payload,
        string? messageId = null,
        string? messageType = null,
        Dictionary<string, object?>? headers = null,
        CancellationToken ct = default);

    Task PublishToRetryAsync(
        string targetQueue,
        string payload,
        int nextAttempt,
        string? messageId = null,
        string? messageType = null,
        Dictionary<string, object?>? headers = null,
        CancellationToken ct = default);
}
