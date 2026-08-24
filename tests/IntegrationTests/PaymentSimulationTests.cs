using EventApp.Contracts.Abstractions;
using EventApp.Contracts.Modules.Payments;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Payments.Application.Abstractions;
using Payments.Application.Commands.CreatePayment;
using Payments.Domain.Entities;
using Payments.Domain.Enums;
using Payments.Infrastructure.Persistence;

namespace IntegrationTests;

[Collection("RabbitMQ")]
public class PaymentSimulationTests : IAsyncLifetime
{
    private readonly RabbitMqFixture _fixture;

    public PaymentSimulationTests(RabbitMqFixture fixture) => _fixture = fixture;

    public Task InitializeAsync() => Task.CompletedTask;
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task CreatePayment_Succeed_CreatesSucceededPayment()
    {
        var bookingId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var eventId = Guid.NewGuid();

        var handler = CreateHandler(bookingId, userId, eventId, 75.50m);

        var command = new CreatePaymentCommand(
            userId,
            bookingId,
            $"idem-{Guid.NewGuid()}",
            "Succeed");

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.Equal("Succeeded", result.Status);
        Assert.False(result.IsReplayed);
        Assert.Equal(bookingId, result.BookingId);
    }

    [Fact]
    public async Task CreatePayment_Idempotent_ReturnsReplayedResult()
    {
        var bookingId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var eventId = Guid.NewGuid();
        var idempotencyKey = $"idem-{Guid.NewGuid()}";

        var handler = CreateHandler(bookingId, userId, eventId, 50m);

        var command = new CreatePaymentCommand(userId, bookingId, idempotencyKey, "Succeed");

        var first = await handler.Handle(command, CancellationToken.None);
        var second = await handler.Handle(command, CancellationToken.None);

        Assert.Equal(first.PaymentId, second.PaymentId);
        Assert.True(second.IsReplayed);
        Assert.Equal("Succeeded", second.Status);
    }

    [Fact]
    public async Task CreatePayment_Fail_CreatesFailedPayment()
    {
        var bookingId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var eventId = Guid.NewGuid();

        var handler = CreateHandler(bookingId, userId, eventId, 100m);

        var command = new CreatePaymentCommand(
            userId,
            bookingId,
            $"idem-{Guid.NewGuid()}",
            "Fail");

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.Equal("Failed", result.Status);
        Assert.False(result.IsReplayed);
        Assert.NotNull(result.FailureReason);
    }

    private CreatePaymentCommandHandler CreateHandler(
        Guid bookingId, Guid userId, Guid eventId, decimal amount)
    {
        var loggerFactory = LoggerFactory.Create(_ => { });

        var bookingSnapshot = new BookingPaymentSnapshot(
            bookingId, userId, eventId, amount, "Pending",
            DateTimeOffset.UtcNow.AddMinutes(10), DateTime.UtcNow);

        var bookingReader = new FakeBookingPaymentReader(bookingSnapshot);
        var bookingClaimer = new FakeBookingPaymentClaimer(bookingSnapshot);

        return new CreatePaymentCommandHandler(
            new InMemoryPaymentsRepository(),
            new InMemoryPaymentsUnitOfWork(),
            new InMemoryOutboxMessageRepository(),
            new FakeMockPaymentProvider(),
            bookingReader,
            bookingClaimer,
            loggerFactory.CreateLogger<CreatePaymentCommandHandler>());
    }

    private class FakeBookingPaymentReader : IBookingPaymentReader
    {
        private readonly BookingPaymentSnapshot? _snapshot;
        public FakeBookingPaymentReader(BookingPaymentSnapshot? snapshot) => _snapshot = snapshot;
        public Task<BookingPaymentSnapshot?> GetSnapshotAsync(
            Guid bookingId, Guid userId, CancellationToken ct = default)
            => Task.FromResult(_snapshot);
    }

    private class FakeMockPaymentProvider : IMockPaymentProvider
    {
        public Task<MockPaymentResult> ProcessAsync(
            MockPaymentRequest request, CancellationToken ct = default)
        {
            var providerRef = $"SIM-{request.PaymentId.ToString("N")[..8].ToUpperInvariant()}";

            if (string.Equals(request.Outcome, "Fail", StringComparison.OrdinalIgnoreCase))
                return Task.FromResult(new MockPaymentResult(false, providerRef, "Simulated payment failure"));

            return Task.FromResult(new MockPaymentResult(true, providerRef, null));
        }
    }

    private class FakeBookingPaymentClaimer : IBookingPaymentClaimer
    {
        private readonly BookingPaymentSnapshot? _snapshot;
        public FakeBookingPaymentClaimer(BookingPaymentSnapshot? snapshot) => _snapshot = snapshot;

        public Task<BookingPaymentClaimResult> ClaimPaymentProcessingAsync(
            Guid bookingId, Guid userId, CancellationToken ct = default)
        {
            if (_snapshot is null)
                return Task.FromResult(new BookingPaymentClaimResult(
                    false, bookingId, Guid.Empty, 0m, "Booking not found."));

            return Task.FromResult(new BookingPaymentClaimResult(
                true, bookingId, _snapshot.EventId, _snapshot.TotalAmount, null));
        }
    }

    private class InMemoryPaymentsRepository : IPaymentsRepository
    {
        private readonly List<Payment> _payments = [];

        public Task<Payment?> GetByIdAsync(Guid id, CancellationToken ct = default)
            => Task.FromResult(_payments.FirstOrDefault(p => p.Id == id));

        public Task<Payment?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken ct = default)
            => Task.FromResult(_payments.FirstOrDefault(p => p.IdempotencyKey == idempotencyKey));

        public void Add(Payment payment) => _payments.Add(payment);
    }

    private class InMemoryPaymentsUnitOfWork : IPaymentsUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(1);
    }

    private class InMemoryOutboxMessageRepository : Payments.Application.Abstractions.IOutboxMessageRepository
    {
        private readonly List<Payments.Domain.Entities.OutboxMessage> _messages = [];

        public void Add(Payments.Domain.Entities.OutboxMessage message) => _messages.Add(message);

        public Task<List<Payments.Domain.Entities.OutboxMessage>> GetPendingBatchAsync(
            int batchSize, CancellationToken ct = default)
        {
            return Task.FromResult(_messages
                .Where(m => m.ProcessedAt == null && m.NextAttemptAt <= DateTime.UtcNow)
                .OrderBy(m => m.NextAttemptAt)
                .Take(batchSize)
                .ToList());
        }

        public Task<List<Payments.Domain.Entities.OutboxMessage>> GetLeaseExpiredBatchAsync(
            TimeSpan leaseDuration, int batchSize, CancellationToken ct = default)
        {
            return Task.FromResult(new List<Payments.Domain.Entities.OutboxMessage>());
        }

        public Task<int> ClaimBatchForPublishingAsync(
            IReadOnlyList<Guid> messageIds, Guid leaseToken, TimeSpan leaseDuration, CancellationToken ct = default)
        {
            return Task.FromResult(0);
        }
    }
}
