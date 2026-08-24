using System.Text.Json;
using Bookings.Application;
using EventApp.Contracts.Messaging;
using EventApp.Contracts.Modules.Bookings;
using EventApp.Infrastructure.Messaging;
using MediatR;
using Microsoft.Extensions.Logging;
using Payments.Application.Commands.ProcessBookingCreated;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace EventApp.Workers.Consumers;

public sealed class PaymentsConsumer : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RabbitMqConnectionFactory _connectionFactory;
    private readonly ILogger<PaymentsConsumer> _logger;
    private IChannel? _channel;

    public PaymentsConsumer(
        IServiceScopeFactory scopeFactory,
        RabbitMqConnectionFactory connectionFactory,
        ILogger<PaymentsConsumer> logger)
    {
        _scopeFactory = scopeFactory;
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);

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
                _logger.LogError(ex, "PaymentsConsumer error. Retrying in 5s...");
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
            queue: QueueNames.PaymentProcess,
            autoAck: true,
            consumer: consumer,
            cancellationToken: ct);

        _logger.LogInformation("PaymentsConsumer listening on queue {Queue}", QueueNames.PaymentProcess);

        consumer.ReceivedAsync += async (_, ea) =>
        {
            try
            {
                var json = System.Text.Encoding.UTF8.GetString(ea.Body.Span);
                var bookingEvent = JsonSerializer.Deserialize<BookingCreatedIntegrationEvent>(json);

                if (bookingEvent is null)
                {
                    _logger.LogWarning("Failed to deserialize BookingCreatedIntegrationEvent");
                    return;
                }

                _logger.LogInformation(
                    "Received BookingCreated for booking {BookingId}",
                    bookingEvent.BookingId);

                using var scope = _scopeFactory.CreateScope();
                var sender = scope.ServiceProvider.GetRequiredService<ISender>();
                await sender.Send(new ProcessBookingCreatedCommand(bookingEvent), ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing BookingCreated message");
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
