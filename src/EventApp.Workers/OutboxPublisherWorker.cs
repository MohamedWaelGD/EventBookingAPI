using EventApp.Contracts.Messaging;
using MediatR;
using BookingsAbs = Bookings.Application.Abstractions;
using PaymentsAbs = Payments.Application.Abstractions;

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

        var bookingsOutbox = scope.ServiceProvider.GetRequiredService<BookingsAbs.IOutboxMessageRepository>();
        var bookingsUow = scope.ServiceProvider.GetRequiredService<BookingsAbs.IBookingsUnitOfWork>();
        var paymentsOutbox = scope.ServiceProvider.GetRequiredService<PaymentsAbs.IOutboxMessageRepository>();
        var paymentsUow = scope.ServiceProvider.GetRequiredService<PaymentsAbs.IPaymentsUnitOfWork>();
        var publisher = scope.ServiceProvider.GetRequiredService<IMessagePublisher>();

        await PublishBookingsBatchAsync(bookingsOutbox, bookingsUow, publisher, ct);
        await PublishPaymentsBatchAsync(paymentsOutbox, paymentsUow, publisher, ct);
    }

    private async Task PublishBookingsBatchAsync(
        BookingsAbs.IOutboxMessageRepository outbox,
        BookingsAbs.IBookingsUnitOfWork uow,
        IMessagePublisher publisher,
        CancellationToken ct)
    {
        var candidates = await outbox.GetPendingBatchAsync(BatchSize, ct);
        if (candidates.Count == 0) return;

        var leaseToken = Guid.NewGuid();
        var claimed = await outbox.ClaimBatchForPublishingAsync(
            candidates.Select(m => m.Id).ToList(), leaseToken, LeaseDuration, ct);

        if (claimed == 0) return;

        logger.LogInformation("Processing {Count} Bookings outbox messages", claimed);

        var messages = await outbox.GetPendingBatchAsync(BatchSize, ct);

        foreach (var message in messages.Where(m => m.LeaseToken == leaseToken))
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
                    "Published Bookings outbox message {MessageId} ({EventType}) to {RoutingKey}",
                    message.Id, message.EventType, message.RoutingKey);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex,
                    "Failed to publish Bookings outbox message {MessageId} (attempt {Attempts})",
                    message.Id, message.Attempts + 1);
                message.MarkFailed(ex.Message, MaxRetryAttempts, TimeSpan.FromSeconds(10));
            }
        }

        await uow.SaveChangesAsync(ct);
    }

    private async Task PublishPaymentsBatchAsync(
        PaymentsAbs.IOutboxMessageRepository outbox,
        PaymentsAbs.IPaymentsUnitOfWork uow,
        IMessagePublisher publisher,
        CancellationToken ct)
    {
        var candidates = await outbox.GetPendingBatchAsync(BatchSize, ct);
        if (candidates.Count == 0) return;

        var leaseToken = Guid.NewGuid();
        var claimed = await outbox.ClaimBatchForPublishingAsync(
            candidates.Select(m => m.Id).ToList(), leaseToken, LeaseDuration, ct);

        if (claimed == 0) return;

        logger.LogInformation("Processing {Count} Payments outbox messages", claimed);

        var messages = await outbox.GetPendingBatchAsync(BatchSize, ct);

        foreach (var message in messages.Where(m => m.LeaseToken == leaseToken))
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
                    "Published Payments outbox message {MessageId} ({EventType}) to {RoutingKey}",
                    message.Id, message.EventType, message.RoutingKey);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex,
                    "Failed to publish Payments outbox message {MessageId} (attempt {Attempts})",
                    message.Id, message.Attempts + 1);
                message.MarkFailed(ex.Message, MaxRetryAttempts, TimeSpan.FromSeconds(10));
            }
        }

        await uow.SaveChangesAsync(ct);
    }

    private async Task ProcessLeaseExpiredAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();

        var bookingsOutbox = scope.ServiceProvider.GetRequiredService<BookingsAbs.IOutboxMessageRepository>();
        var bookingsUow = scope.ServiceProvider.GetRequiredService<BookingsAbs.IBookingsUnitOfWork>();
        var paymentsOutbox = scope.ServiceProvider.GetRequiredService<PaymentsAbs.IOutboxMessageRepository>();
        var paymentsUow = scope.ServiceProvider.GetRequiredService<PaymentsAbs.IPaymentsUnitOfWork>();

        await RecoverBookingsLeasesAsync(bookingsOutbox, bookingsUow, ct);
        await RecoverPaymentsLeasesAsync(paymentsOutbox, paymentsUow, ct);
    }

    private async Task RecoverBookingsLeasesAsync(
        BookingsAbs.IOutboxMessageRepository outbox,
        BookingsAbs.IBookingsUnitOfWork uow,
        CancellationToken ct)
    {
        var expiredLeases = await outbox.GetLeaseExpiredBatchAsync(LeaseDuration, BatchSize, ct);
        if (expiredLeases.Count == 0) return;

        logger.LogInformation("Recovering {Count} Bookings outbox messages with expired leases", expiredLeases.Count);
        foreach (var message in expiredLeases) message.ReleaseLease();
        await uow.SaveChangesAsync(ct);
    }

    private async Task RecoverPaymentsLeasesAsync(
        PaymentsAbs.IOutboxMessageRepository outbox,
        PaymentsAbs.IPaymentsUnitOfWork uow,
        CancellationToken ct)
    {
        var expiredLeases = await outbox.GetLeaseExpiredBatchAsync(LeaseDuration, BatchSize, ct);
        if (expiredLeases.Count == 0) return;

        logger.LogInformation("Recovering {Count} Payments outbox messages with expired leases", expiredLeases.Count);
        foreach (var message in expiredLeases) message.ReleaseLease();
        await uow.SaveChangesAsync(ct);
    }
}
