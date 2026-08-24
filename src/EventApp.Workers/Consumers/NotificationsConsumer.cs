using System.Text.Json;
using EventApp.Contracts.Messaging;
using EventApp.Contracts.Modules.Payments;
using EventApp.Contracts.Modules.Bookings;
using EventApp.Infrastructure.Messaging;
using MediatR;
using Microsoft.Extensions.Logging;
using Notifications.Application;
using Notifications.Application.Commands.ProcessPaymentCompleted;
using Notifications.Application.Commands.ProcessPaymentFailed;
using Notifications.Application.Commands.ProcessBookingCancelled;
using Notifications.Application.Commands.ProcessBookingExpired;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace EventApp.Workers.Consumers;

public sealed class NotificationsConsumer : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RabbitMqConnectionFactory _connectionFactory;
    private readonly ILogger<NotificationsConsumer> _logger;
    private IChannel? _channel;

    private const string QueueName = QueueNames.NotificationSend;
    private const ushort PrefetchCount = 5;
    private const int MaxRetryAttempts = 3;

    public NotificationsConsumer(
        IServiceScopeFactory scopeFactory,
        RabbitMqConnectionFactory connectionFactory,
        ILogger<NotificationsConsumer> logger)
    {
        _scopeFactory = scopeFactory;
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(6), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ConsumeLoopAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "NotificationsConsumer error. Retrying in 5s...");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task ConsumeLoopAsync(CancellationToken ct)
    {
        var connection = await _connectionFactory.GetConnectionAsync(ct);
        _channel = await connection.CreateChannelAsync(cancellationToken: ct);

        await _channel.BasicQosAsync(prefetchSize: 0, prefetchCount: PrefetchCount, global: false, cancellationToken: ct);

        await RabbitMqTopology.DeclareAsync(_channel, ct);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        await _channel.BasicConsumeAsync(
            queue: QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: ct);

        _logger.LogInformation("NotificationsConsumer listening on queue {Queue}", QueueName);

        consumer.ReceivedAsync += async (_, ea) =>
        {
            var retryAttempt = GetRetryAttempt(ea);
            var correlationId = GetCorrelationId(ea);

            using var scope = _scopeFactory.CreateScope();
            var logger = scope.ServiceProvider.GetRequiredService<ILogger<NotificationsConsumer>>();

            using var correlationScope = logger.BeginScope(new Dictionary<string, object?>
            {
                ["CorrelationId"] = correlationId ?? "unknown",
                ["MessageId"] = ea.BasicProperties.MessageId ?? "unknown",
                ["RetryAttempt"] = retryAttempt
            });

            try
            {
                var json = System.Text.Encoding.UTF8.GetString(ea.Body.Span);
                var eventType = GetEventType(ea);

                var sender = scope.ServiceProvider.GetRequiredService<ISender>();

                if (eventType?.Contains("PaymentCompleted") == true)
                {
                    var paymentCompleted = JsonSerializer.Deserialize<PaymentCompletedIntegrationEvent>(json);
                    if (paymentCompleted is null)
                    {
                        logger.LogWarning("Failed to deserialize PaymentCompletedIntegrationEvent, sending to DLQ");
                        await SendToDlqAsync(ea, "Deserialization failed");
                        return;
                    }

                    logger.LogInformation(
                        "Received PaymentCompleted for booking {BookingId} (MessageId {MessageId}, attempt {Attempt})",
                        paymentCompleted.BookingId,
                        paymentCompleted.MessageId,
                        retryAttempt);

                    await sender.Send(new ProcessPaymentCompletedCommand(paymentCompleted), ct);
                }
                else if (eventType?.Contains("PaymentFailed") == true)
                {
                    var paymentFailed = JsonSerializer.Deserialize<PaymentFailedIntegrationEvent>(json);
                    if (paymentFailed is null)
                    {
                        logger.LogWarning("Failed to deserialize PaymentFailedIntegrationEvent, sending to DLQ");
                        await SendToDlqAsync(ea, "Deserialization failed");
                        return;
                    }

                    logger.LogInformation(
                        "Received PaymentFailed for booking {BookingId} (MessageId {MessageId}, attempt {Attempt})",
                        paymentFailed.BookingId,
                        paymentFailed.MessageId,
                        retryAttempt);

                    await sender.Send(new ProcessPaymentFailedCommand(paymentFailed), ct);
                }
                else if (eventType?.Contains("BookingCancelled") == true)
                {
                    var bookingCancelled = JsonSerializer.Deserialize<BookingCancelledIntegrationEvent>(json);
                    if (bookingCancelled is null)
                    {
                        logger.LogWarning("Failed to deserialize BookingCancelledIntegrationEvent, sending to DLQ");
                        await SendToDlqAsync(ea, "Deserialization failed");
                        return;
                    }

                    logger.LogInformation(
                        "Received BookingCancelled for booking {BookingId} (MessageId {MessageId}, attempt {Attempt})",
                        bookingCancelled.BookingId,
                        bookingCancelled.MessageId,
                        retryAttempt);

                    await sender.Send(new ProcessBookingCancelledCommand(bookingCancelled), ct);
                }
                else if (eventType?.Contains("BookingExpired") == true)
                {
                    var bookingExpired = JsonSerializer.Deserialize<BookingExpiredIntegrationEvent>(json);
                    if (bookingExpired is null)
                    {
                        logger.LogWarning("Failed to deserialize BookingExpiredIntegrationEvent, sending to DLQ");
                        await SendToDlqAsync(ea, "Deserialization failed");
                        return;
                    }

                    logger.LogInformation(
                        "Received BookingExpired for booking {BookingId} (MessageId {MessageId}, attempt {Attempt})",
                        bookingExpired.BookingId,
                        bookingExpired.MessageId,
                        retryAttempt);

                    await sender.Send(new ProcessBookingExpiredCommand(bookingExpired), ct);
                }
                else
                {
                    logger.LogWarning(
                        "Unknown or missing EventType header '{EventType}', sending to DLQ",
                        eventType);
                    await SendToDlqAsync(ea, $"Unknown EventType: {eventType}");
                    return;
                }

                await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: ct);

                logger.LogInformation("Successfully processed notification event from queue {Queue}", QueueName);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error processing notification message (attempt {Attempt})", retryAttempt);

                if (retryAttempt >= MaxRetryAttempts)
                {
                    await SendToDlqAsync(ea, ex.Message);
                }
                else
                {
                    await SendToRetryAsync(ea, retryAttempt + 1);
                }
            }
        };

        while (!ct.IsCancellationRequested && _channel is { IsOpen: true })
        {
            await Task.Delay(TimeSpan.FromSeconds(1), ct);
        }
    }

    private static string? GetEventType(BasicDeliverEventArgs ea)
    {
        if (ea.BasicProperties.Headers?.TryGetValue("EventType", out var typeObj) != true)
            return null;

        return typeObj is byte[] typeBytes
            ? System.Text.Encoding.UTF8.GetString(typeBytes)
            : typeObj?.ToString();
    }

    private static string? GetCorrelationId(BasicDeliverEventArgs ea)
    {
        if (ea.BasicProperties.Headers?.TryGetValue("CorrelationId", out var corrObj) != true)
            return null;

        return corrObj is byte[] corrBytes
            ? System.Text.Encoding.UTF8.GetString(corrBytes)
            : corrObj?.ToString();
    }

    private static int GetRetryAttempt(BasicDeliverEventArgs ea)
    {
        if (ea.BasicProperties.Headers != null &&
            ea.BasicProperties.Headers.TryGetValue("RetryAttempt", out var retryObj) &&
            retryObj is byte[] retryBytes)
        {
            var retryStr = System.Text.Encoding.UTF8.GetString(retryBytes);
            if (int.TryParse(retryStr, out var attempt))
                return attempt;
        }
        return 1;
    }

    private async Task SendToRetryAsync(BasicDeliverEventArgs ea, int nextAttempt)
    {
        var headers = ea.BasicProperties.Headers ?? new Dictionary<string, object?>();
        headers["RetryAttempt"] = nextAttempt.ToString();
        headers["OriginalQueue"] = QueueName;

        var retryQueue = QueueNames.RetryQueue(QueueName, nextAttempt);

        var properties = new BasicProperties
        {
            Persistent = true,
            ContentType = ea.BasicProperties.ContentType,
            MessageId = ea.BasicProperties.MessageId,
            Type = ea.BasicProperties.Type,
            Headers = headers
        };

        await _channel.BasicPublishAsync(
            exchange: "",
            routingKey: retryQueue,
            mandatory: false,
            basicProperties: properties,
            body: ea.Body,
            cancellationToken: CancellationToken.None);

        await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: CancellationToken.None);

        _logger.LogInformation(
            "Message sent to retry queue {RetryQueue} (attempt {Attempt})",
            retryQueue,
            nextAttempt);
    }

    private async Task SendToDlqAsync(BasicDeliverEventArgs ea, string reason)
    {
        var headers = ea.BasicProperties.Headers ?? new Dictionary<string, object?>();
        headers["DlqReason"] = reason;
        headers["FailedAt"] = DateTime.UtcNow.ToString("O");
        headers["OriginalQueue"] = QueueName;

        var dlqQueue = QueueNames.Dlq(QueueName);

        var properties = new BasicProperties
        {
            Persistent = true,
            ContentType = ea.BasicProperties.ContentType,
            MessageId = ea.BasicProperties.MessageId,
            Type = ea.BasicProperties.Type,
            Headers = headers
        };

        await _channel.BasicPublishAsync(
            exchange: "",
            routingKey: dlqQueue,
            mandatory: false,
            basicProperties: properties,
            body: ea.Body,
            cancellationToken: CancellationToken.None);

        await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: CancellationToken.None);

        _logger.LogWarning(
            "Message sent to DLQ {DlqQueue}: {Reason}",
            dlqQueue,
            reason);
    }

    public override void Dispose()
    {
        _channel?.Dispose();
        base.Dispose();
    }
}
