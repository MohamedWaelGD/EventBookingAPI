using System.Text;
using System.Text.Json;
using EventApp.Contracts.IntegrationEvents;
using EventApp.Contracts.Messaging;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace EventApp.Infrastructure.Messaging;

public sealed class RabbitMqPublisher : IMessagePublisher, IDisposable
{
    private readonly RabbitMqConnectionFactory _connectionFactory;
    private readonly ILogger<RabbitMqPublisher> _logger;
    private IChannel? _channel;
    private bool _disposed;

    public RabbitMqPublisher(
        RabbitMqConnectionFactory connectionFactory,
        ILogger<RabbitMqPublisher> logger)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    public async Task PublishAsync<T>(T message, CancellationToken ct = default)
        where T : class, IIntegrationEvent
    {
        var channel = await GetChannelAsync(ct);
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));

        var properties = new BasicProperties
        {
            Persistent = true,
            ContentType = "application/json",
            MessageId = message.MessageId.ToString(),
            Type = typeof(T).FullName,
            Headers = new Dictionary<string, object?>()
        };

        if (message.CorrelationId.HasValue)
            properties.Headers!["CorrelationId"] = message.CorrelationId.Value.ToString();

        var routingKey = GetRoutingKey<T>();

        await channel.BasicPublishAsync(
            exchange: RabbitMqTopology.ExchangeName,
            routingKey: routingKey,
            mandatory: true,
            basicProperties: properties,
            body: body,
            ct);

        _logger.LogInformation(
            "Published {EventType} to {RoutingKey} with MessageId {MessageId}",
            typeof(T).Name,
            routingKey,
            message.MessageId);
    }

    public async Task PublishDirectAsync(
        string routingKey,
        string payload,
        string? messageId = null,
        string? messageType = null,
        Dictionary<string, object?>? headers = null,
        CancellationToken ct = default)
    {
        var channel = await GetChannelAsync(ct);
        var body = Encoding.UTF8.GetBytes(payload);

        var properties = new BasicProperties
        {
            Persistent = true,
            ContentType = "application/json",
            MessageId = messageId,
            Type = messageType,
            Headers = headers ?? new Dictionary<string, object?>()
        };

        await channel.BasicPublishAsync(
            exchange: RabbitMqTopology.ExchangeName,
            routingKey: routingKey,
            mandatory: true,
            basicProperties: properties,
            body: body,
            ct);

        _logger.LogDebug(
            "Published direct message to {RoutingKey} with MessageId {MessageId}",
            routingKey,
            messageId);
    }

    public async Task PublishToRetryAsync(
        string targetQueue,
        string payload,
        int nextAttempt,
        string? messageId = null,
        string? messageType = null,
        Dictionary<string, object?>? headers = null,
        CancellationToken ct = default)
    {
        var retryQueue = QueueNames.RetryQueue(targetQueue, nextAttempt);
        var channel = await GetChannelAsync(ct);
        var body = Encoding.UTF8.GetBytes(payload);

        var properties = new BasicProperties
        {
            Persistent = true,
            ContentType = "application/json",
            MessageId = messageId,
            Type = messageType,
            Headers = headers ?? new Dictionary<string, object?>()
        };

        await channel.BasicPublishAsync(
            exchange: RabbitMqTopology.ExchangeName,
            routingKey: retryQueue,
            mandatory: true,
            basicProperties: properties,
            body: body,
            ct);

        _logger.LogDebug(
            "Published message to retry queue {RetryQueue} (attempt {Attempt})",
            retryQueue,
            nextAttempt);
    }

    private async Task<IChannel> GetChannelAsync(CancellationToken ct)
    {
        if (_channel is { IsOpen: true })
            return _channel;

        var connection = await _connectionFactory.GetConnectionAsync(ct);
        _channel = await connection.CreateChannelAsync(cancellationToken: ct);
        return _channel;
    }

    private static string GetRoutingKey<T>() where T : class, IIntegrationEvent
    {
        if (typeof(T).FullName == typeof(EventApp.Contracts.Modules.Bookings.BookingCreatedIntegrationEvent).FullName)
            return QueueNames.BookingCreated;
        if (typeof(T).FullName == typeof(EventApp.Contracts.Modules.Bookings.BookingExpiredIntegrationEvent).FullName)
            return QueueNames.BookingExpired;

        var typeName = typeof(T).Name;

        return typeName switch
        {
            "PaymentCompletedIntegrationEvent" => QueueNames.PaymentCompleted,
            "PaymentFailedIntegrationEvent" => QueueNames.PaymentFailed,
            _ => typeName.ToLowerInvariant().Replace("integrationevent", "")
        };
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _channel?.Dispose();
    }
}
