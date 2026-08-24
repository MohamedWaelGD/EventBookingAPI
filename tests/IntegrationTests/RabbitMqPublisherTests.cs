using System.Text;
using System.Text.Json;
using EventApp.Contracts.Configuration;
using EventApp.Contracts.Messaging;
using EventApp.Contracts.Modules.Bookings;
using EventApp.Infrastructure.Messaging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace IntegrationTests;

[Collection("RabbitMQ")]
public class RabbitMqPublisherTests : IAsyncLifetime
{
    private readonly RabbitMqFixture _fixture;

    public RabbitMqPublisherTests(RabbitMqFixture fixture) => _fixture = fixture;

    public Task InitializeAsync() => Task.CompletedTask;
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task PublishAsync_SendsMessageToQueue()
    {
        var options = Options.Create(_fixture.CreateOptions());
        using var loggerFactory = LoggerFactory.Create(_ => { });
        var connFactory = new RabbitMqConnectionFactory(options, loggerFactory.CreateLogger<RabbitMqConnectionFactory>());
        using var publisher = new RabbitMqPublisher(connFactory, loggerFactory.CreateLogger<RabbitMqPublisher>());

        var connection = await connFactory.GetConnectionAsync();
        var channel = await connection.CreateChannelAsync();
        await RabbitMqTopology.DeclareAsync(channel);

        var bookingEvent = new BookingCreatedIntegrationEvent
        {
            EventId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            BookingId = Guid.NewGuid(),
            TotalAmount = 99.99m,
            ReservationExpiresAt = DateTime.UtcNow.AddMinutes(10),
            OccurredOn = DateTime.UtcNow,
            CorrelationId = Guid.NewGuid()
        };

        await publisher.PublishAsync(bookingEvent);

        var received = await ConsumeMessageAsync(connection, QueueNames.BookingCreated, TimeSpan.FromSeconds(5));

        Assert.NotNull(received);
        var deserialized = JsonSerializer.Deserialize<BookingCreatedIntegrationEvent>(received!);
        Assert.NotNull(deserialized);
        Assert.Equal(bookingEvent.BookingId, deserialized.BookingId);
        Assert.Equal(bookingEvent.UserId, deserialized.UserId);
        Assert.Equal(bookingEvent.TotalAmount, deserialized.TotalAmount);
        Assert.Equal(bookingEvent.CorrelationId, deserialized.CorrelationId);
    }

    [Fact]
    public async Task Topology_DeclaresAllExpectedQueues()
    {
        var connection = await RabbitMqConnectionFactoryFromFixture();
        var channel = await connection.CreateChannelAsync();
        await RabbitMqTopology.DeclareAsync(channel);

        var expectedQueues = new[]
        {
            QueueNames.BookingCreated,
            QueueNames.BookingExpired,
            QueueNames.PaymentProcess,
            QueueNames.PaymentCompleted,
            QueueNames.PaymentFailed,
            QueueNames.NotificationSend
        };

        foreach (var queue in expectedQueues)
        {
            var result = await channel.QueueDeclarePassiveAsync(queue);
            Assert.True(result.MessageCount >= 0);
        }
    }

    private async Task<IConnection> RabbitMqConnectionFactoryFromFixture()
    {
        var options = Options.Create(_fixture.CreateOptions());
        using var loggerFactory = LoggerFactory.Create(_ => { });
        var connFactory = new RabbitMqConnectionFactory(options, loggerFactory.CreateLogger<RabbitMqConnectionFactory>());
        return await connFactory.GetConnectionAsync();
    }

    private async Task<string?> ConsumeMessageAsync(IConnection connection, string queue, TimeSpan timeout)
    {
        var channel = await connection.CreateChannelAsync();
        var consumer = new AsyncEventingBasicConsumer(channel);
        string? result = null;
        var tcs = new TaskCompletionSource<string?>();

        consumer.ReceivedAsync += async (_, ea) =>
        {
            result = Encoding.UTF8.GetString(ea.Body.Span);
            tcs.SetResult(result);
            await Task.CompletedTask;
        };

        await channel.BasicConsumeAsync(queue: queue, autoAck: true, consumer: consumer);

        var completed = await Task.WhenAny(tcs.Task, Task.Delay(timeout));
        await channel.DisposeAsync();

        return completed == tcs.Task ? tcs.Task.Result : null;
    }
}
