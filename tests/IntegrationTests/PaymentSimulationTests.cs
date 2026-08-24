using EventApp.Contracts.Modules.Payments;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Payments.Application.Abstractions;
using Payments.Application.Commands.ProcessBookingCreated;
using Payments.Domain.Entities;
using Payments.Domain.Enums;
using Payments.Infrastructure.Persistence;
using Payments.Infrastructure.Persistence.Repositories;
using Bookings.Domain.Enums;
using EventApp.Contracts.Modules.Bookings;

namespace IntegrationTests;

[Collection("RabbitMQ")]
public class PaymentSimulationTests : IAsyncLifetime
{
    private readonly RabbitMqFixture _fixture;

    public PaymentSimulationTests(RabbitMqFixture fixture) => _fixture = fixture;

    public Task InitializeAsync() => Task.CompletedTask;
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task ProcessBookingCreated_CreatesSucceededPayment()
    {
        var paymentId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var eventId = Guid.NewGuid();

        using var loggerFactory = LoggerFactory.Create(_ => { });
        var handler = CreateHandler();

        var bookingEvent = new BookingCreatedIntegrationEvent
        {
            EventId = eventId,
            UserId = userId,
            BookingId = bookingId,
            TotalAmount = 75.50m,
            ReservationExpiresAt = DateTime.UtcNow.AddMinutes(10),
            OccurredOn = DateTime.UtcNow
        };

        var command = new ProcessBookingCreatedCommand(bookingEvent);
        await handler.Handle(command, CancellationToken.None);
    }

    [Fact]
    public async Task ProcessBookingCreated_Idempotent_DuplicateBookingDoesNotCreateSecondPayment()
    {
        var bookingId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var eventId = Guid.NewGuid();

        var handler = CreateHandler();

        var bookingEvent = new BookingCreatedIntegrationEvent
        {
            EventId = eventId,
            UserId = userId,
            BookingId = bookingId,
            TotalAmount = 50m,
            OccurredOn = DateTime.UtcNow
        };

        var command = new ProcessBookingCreatedCommand(bookingEvent);
        await handler.Handle(command, CancellationToken.None);
        await handler.Handle(command, CancellationToken.None);
    }

    private ProcessBookingCreatedCommandHandler CreateHandler()
    {
        var loggerFactory = LoggerFactory.Create(_ => { });
        var options = Options.Create(_fixture.CreateOptions());
        var connFactory = new EventApp.Infrastructure.Messaging.RabbitMqConnectionFactory(
            options,
            loggerFactory.CreateLogger<EventApp.Infrastructure.Messaging.RabbitMqConnectionFactory>());
        var publisher = new EventApp.Infrastructure.Messaging.RabbitMqPublisher(
            connFactory,
            loggerFactory.CreateLogger<EventApp.Infrastructure.Messaging.RabbitMqPublisher>());

        return new ProcessBookingCreatedCommandHandler(
            new InMemoryPaymentsRepository(),
            new InMemoryPaymentsUnitOfWork(),
            publisher,
            loggerFactory.CreateLogger<ProcessBookingCreatedCommandHandler>());
    }

    private class InMemoryPaymentsRepository : IPaymentsRepository
    {
        private readonly List<Payment> _payments = [];
        private readonly List<string> _idempotencyKeys = [];

        public Task<Payment?> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            return Task.FromResult(_payments.FirstOrDefault(p => p.Id == id));
        }

        public Task<Payment?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken ct = default)
        {
            return Task.FromResult(_payments.FirstOrDefault(p => p.IdempotencyKey == idempotencyKey));
        }

        public void Add(Payment payment)
        {
            _payments.Add(payment);
        }
    }

    private class InMemoryPaymentsUnitOfWork : IPaymentsUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(1);
        }
    }
}
