using EventApp.Contracts.Messaging;
using RabbitMQ.Client;

namespace EventApp.Infrastructure.Messaging;

public static class RabbitMqTopology
{
    public const string ExchangeName = "eventapp";

    public static async Task DeclareAsync(IChannel channel, CancellationToken ct = default)
    {
        await channel.ExchangeDeclareAsync(
            exchange: ExchangeName,
            type: ExchangeType.Direct,
            durable: true,
            cancellationToken: ct);

        var queues = new[]
        {
            QueueNames.BookingCreated,
            QueueNames.BookingExpired,
            QueueNames.PaymentProcess,
            QueueNames.PaymentCompleted,
            QueueNames.PaymentFailed,
            QueueNames.NotificationSend
        };

        foreach (var queue in queues)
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
        }
    }
}
