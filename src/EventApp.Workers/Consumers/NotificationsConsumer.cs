using System.Text.Json;
using EventApp.Contracts.Messaging;
using EventApp.Contracts.Modules.Payments;
using EventApp.Infrastructure.Messaging;
using MediatR;
using Microsoft.Extensions.Logging;
using Notifications.Application;
using Notifications.Application.Commands.ProcessPaymentCompleted;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace EventApp.Workers.Consumers;

public sealed class NotificationsConsumer : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RabbitMqConnectionFactory _connectionFactory;
    private readonly ILogger<NotificationsConsumer> _logger;
    private IChannel? _channel;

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

        await RabbitMqTopology.DeclareAsync(_channel, ct);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        await _channel.BasicConsumeAsync(
            queue: QueueNames.NotificationSend,
            autoAck: true,
            consumer: consumer,
            cancellationToken: ct);

        _logger.LogInformation("NotificationsConsumer listening on queue {Queue}", QueueNames.NotificationSend);

        consumer.ReceivedAsync += async (_, ea) =>
        {
            try
            {
                var json = System.Text.Encoding.UTF8.GetString(ea.Body.Span);
                var paymentEvent = JsonSerializer.Deserialize<PaymentCompletedIntegrationEvent>(json);

                if (paymentEvent is null)
                {
                    _logger.LogWarning("Failed to deserialize PaymentCompletedIntegrationEvent");
                    return;
                }

                _logger.LogInformation(
                    "Received PaymentCompleted for booking {BookingId}",
                    paymentEvent.BookingId);

                using var scope = _scopeFactory.CreateScope();
                var sender = scope.ServiceProvider.GetRequiredService<ISender>();
                await sender.Send(new ProcessPaymentCompletedCommand(paymentEvent), ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing PaymentCompleted message");
            }
        };

        while (!ct.IsCancellationRequested && _channel is { IsOpen: true })
        {
            await Task.Delay(TimeSpan.FromSeconds(1), ct);
        }
    }

    public override void Dispose()
    {
        _channel?.Dispose();
        base.Dispose();
    }
}
