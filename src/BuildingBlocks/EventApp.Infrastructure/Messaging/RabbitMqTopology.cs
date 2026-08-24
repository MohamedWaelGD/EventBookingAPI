using EventApp.Contracts.Messaging;
using RabbitMQ.Client;

namespace EventApp.Infrastructure.Messaging;

public static class RabbitMqTopology
{
    public const string ExchangeName = "eventapp";

    private static readonly int[] RetryDelaysMs = [10_000, 60_000, 300_000];

    private static readonly string[] ProcessingQueues =
    [
        QueueNames.BookingCreated,
        QueueNames.BookingExpired,
        QueueNames.PaymentProcess,
        QueueNames.PaymentCompleted,
        QueueNames.PaymentResult,
        QueueNames.PaymentFailed,
        QueueNames.NotificationSend
    ];

    public static async Task DeclareAsync(IChannel channel, CancellationToken ct = default)
    {
        await channel.ExchangeDeclareAsync(
            exchange: ExchangeName,
            type: ExchangeType.Direct,
            durable: true,
            cancellationToken: ct);

        foreach (var queue in ProcessingQueues)
        {
            await DeclareQueueWithRetryAndDlqAsync(channel, queue, ct);
        }
    }

    private static async Task DeclareQueueWithRetryAndDlqAsync(
        IChannel channel, string queue, CancellationToken ct)
    {
        await channel.QueueDeclareAsync(
            queue: queue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: ct);

        await channel.QueueBindAsync(
            queue: queue,
            exchange: ExchangeName,
            routingKey: queue,
            cancellationToken: ct);

        for (var i = 0; i < RetryDelaysMs.Length; i++)
        {
            var retryQueue = QueueNames.RetryQueue(queue, i + 1);
            var retryArgs = new Dictionary<string, object?>
            {
                { "x-dead-letter-exchange", "" },
                { "x-dead-letter-routing-key", queue },
                { "x-message-ttl", RetryDelaysMs[i] }
            };

            await channel.QueueDeclareAsync(
                queue: retryQueue,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: retryArgs,
                cancellationToken: ct);

            await channel.QueueBindAsync(
                queue: retryQueue,
                exchange: ExchangeName,
                routingKey: retryQueue,
                cancellationToken: ct);
        }

        var dlqName = QueueNames.Dlq(queue);
        var dlqArgs = new Dictionary<string, object?>
        {
            { "x-dead-letter-exchange", "" },
            { "x-dead-letter-routing-key", queue }
        };

        await channel.QueueDeclareAsync(
            queue: dlqName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: dlqArgs,
            cancellationToken: ct);

        await channel.QueueBindAsync(
            queue: dlqName,
            exchange: ExchangeName,
            routingKey: dlqName,
            cancellationToken: ct);
    }
}
