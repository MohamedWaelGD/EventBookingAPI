using System.Text.Json;
using Bookings.Application.Abstractions;
using EventApp.Contracts.Messaging;
using MediatR;
using RabbitMQ.Client;

namespace EventApp.Workers;

public class OutboxPublisherWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<OutboxPublisherWorker> logger)
    : BackgroundService
{
    private const int BatchSize = 20;
    private static readonly TimeSpan LeaseDuration = TimeSpan.FromMinutes(5);
    private const int MaxRetryAttempts = 3;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PublishOutboxMessagesAsync(stoppingToken);
                await ProcessLeaseExpiredAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error in OutboxPublisherWorker");
            }

            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }

    private async Task PublishOutboxMessagesAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var outboxRepository = scope.ServiceProvider.GetRequiredService<IOutboxMessageRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IBookingsUnitOfWork>();
        var publisher = scope.ServiceProvider.GetRequiredService<IMessagePublisher>();

        var pendingMessages = await outboxRepository.GetPendingBatchAsync(BatchSize, ct);

        if (pendingMessages.Count == 0)
            return;

        logger.LogInformation("Processing {Count} outbox messages", pendingMessages.Count);

        foreach (var message in pendingMessages)
        {
            var leaseToken = Guid.NewGuid();
            message.ClaimLease(leaseToken, LeaseDuration);
            await unitOfWork.SaveChangesAsync(ct);
        }

        foreach (var message in pendingMessages)
        {
            try
            {
                var headers = new Dictionary<string, object?>
                {
                    { "EventType", message.EventType },
                    { "OriginalMessageId", message.MessageId.ToString() }
                };

                if (message.CorrelationId.HasValue)
                    headers["CorrelationId"] = message.CorrelationId.Value.ToString();

                await publisher.PublishDirectAsync(
                    routingKey: message.RoutingKey,
                    payload: message.Payload,
                    messageId: message.MessageId.ToString(),
                    messageType: message.EventType,
                    headers: headers,
                    ct: ct);

                message.MarkPublished();
                logger.LogInformation(
                    "Published outbox message {MessageId} ({EventType}) to {RoutingKey}",
                    message.Id,
                    message.EventType,
                    message.RoutingKey);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex,
                    "Failed to publish outbox message {MessageId} (attempt {Attempts})",
                    message.Id,
                    message.Attempts + 1);

                message.MarkFailed(ex.Message, MaxRetryAttempts, TimeSpan.FromSeconds(10));
            }
        }

        await unitOfWork.SaveChangesAsync(ct);
    }

    private async Task ProcessLeaseExpiredAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var outboxRepository = scope.ServiceProvider.GetRequiredService<IOutboxMessageRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IBookingsUnitOfWork>();

        var expiredLeases = await outboxRepository.GetLeaseExpiredBatchAsync(LeaseDuration, BatchSize, ct);

        if (expiredLeases.Count == 0)
            return;

        logger.LogInformation("Recovering {Count} outbox messages with expired leases", expiredLeases.Count);

        foreach (var message in expiredLeases)
        {
            message.ReleaseLease();
        }

        await unitOfWork.SaveChangesAsync(ct);
    }
}
