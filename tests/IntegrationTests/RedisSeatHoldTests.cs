using EventApp.Contracts.Abstractions;
using EventApp.Contracts.Configuration;
using EventApp.Infrastructure.Caching;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace IntegrationTests;

public class RedisSeatHoldTests : IAsyncLifetime
{
    private readonly RedisFixture _fixture = new();
    private IConnectionMultiplexer _connection = null!;

    public async Task InitializeAsync()
    {
        await _fixture.InitializeAsync();
        _connection = _fixture.CreateConnectionMultiplexer();
    }

    public async Task DisposeAsync()
    {
        _connection.Dispose();
        await _fixture.DisposeAsync();
    }

    private ISeatHoldStore CreateStore(string prefix = "test:hold:")
    {
        var options = Options.Create(new RedisOptions
        {
            ConnectionString = _fixture.ConnectionString,
            BookingHoldKeyPrefix = prefix,
            BookingHoldTtlSeconds = 60
        });

        var logger = new LoggerFactory().CreateLogger<RedisSeatHoldStore>();
        return new RedisSeatHoldStore(_connection, options, logger);
    }

    [Fact]
    public async Task TryAcquireMultipleHoldAsync_AllAvailable_ReturnsSuccess()
    {
        var store = CreateStore();
        var eventId = Guid.NewGuid();
        var seats = new[] { Guid.NewGuid(), Guid.NewGuid() };
        var bookingId = Guid.NewGuid();

        var result = await store.TryAcquireMultipleHoldAsync(
            eventId, seats, bookingId, TimeSpan.FromSeconds(30));

        Assert.True(result.Success);
        Assert.Equal(2, result.AcquiredCount);
        Assert.Empty(result.AlreadyHeldSeatIds);
    }

    [Fact]
    public async Task TryAcquireMultipleHoldAsync_OneAlreadyHeld_FailsAll()
    {
        var store = CreateStore();
        var eventId = Guid.NewGuid();
        var seat1 = Guid.NewGuid();
        var seat2 = Guid.NewGuid();

        await store.TryAcquireMultipleHoldAsync(
            eventId, new[] { seat1 }, Guid.NewGuid(), TimeSpan.FromSeconds(30));

        var result = await store.TryAcquireMultipleHoldAsync(
            eventId, new[] { seat1, seat2 }, Guid.NewGuid(), TimeSpan.FromSeconds(30));

        Assert.False(result.Success);
        Assert.Single(result.AlreadyHeldSeatIds, seat1);
    }

    [Fact]
    public async Task TryAcquireMultipleHoldAsync_ReservationAlreadyExists_FailsAndReportsIt()
    {
        var store = CreateStore();
        var eventId = Guid.NewGuid();
        var seatId = Guid.NewGuid();
        var booking1 = Guid.NewGuid();
        var booking2 = Guid.NewGuid();

        await store.TryAcquireMultipleHoldAsync(
            eventId, new[] { seatId }, booking1, TimeSpan.FromSeconds(30));

        var result = await store.TryAcquireMultipleHoldAsync(
            eventId, new[] { seatId }, booking2, TimeSpan.FromSeconds(30));

        Assert.False(result.Success);
        Assert.Equal(seatId, result.AlreadyHeldSeatIds[0]);
    }

    [Fact]
    public async Task TryAcquireMultipleHoldAsync_AfterRelease_Succeeds()
    {
        var store = CreateStore();
        var eventId = Guid.NewGuid();
        var seatId = Guid.NewGuid();
        var booking1 = Guid.NewGuid();
        var booking2 = Guid.NewGuid();

        await store.TryAcquireMultipleHoldAsync(
            eventId, new[] { seatId }, booking1, TimeSpan.FromSeconds(30));
        await store.ReleaseAllHoldAsync(eventId, new[] { seatId }, booking1);

        var result = await store.TryAcquireMultipleHoldAsync(
            eventId, new[] { seatId }, booking2, TimeSpan.FromSeconds(30));

        Assert.True(result.Success);
    }

    [Fact]
    public async Task ReleaseAllHoldAsync_OwnerBooking_ReleasesKeys()
    {
        var store = CreateStore();
        var eventId = Guid.NewGuid();
        var seatId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();

        await store.TryAcquireMultipleHoldAsync(
            eventId, new[] { seatId }, bookingId, TimeSpan.FromSeconds(30));
        await store.ReleaseAllHoldAsync(eventId, new[] { seatId }, bookingId);

        var db = _connection.GetDatabase();
        var key = $"test:hold:{eventId}:{seatId}";
        var value = await db.StringGetAsync(key);
        Assert.True(value.IsNullOrEmpty);
    }

    [Fact]
    public async Task ReleaseAllHoldAsync_DifferentBooking_DoesNotRelease()
    {
        var store = CreateStore();
        var eventId = Guid.NewGuid();
        var seatId = Guid.NewGuid();
        var booking1 = Guid.NewGuid();
        var booking2 = Guid.NewGuid();

        await store.TryAcquireMultipleHoldAsync(
            eventId, new[] { seatId }, booking1, TimeSpan.FromSeconds(30));
        await store.ReleaseAllHoldAsync(eventId, new[] { seatId }, booking2);

        var db = _connection.GetDatabase();
        var key = $"test:hold:{eventId}:{seatId}";
        var value = await db.StringGetAsync(key);
        Assert.Equal(booking1.ToString(), value.ToString());
    }

    [Fact]
    public async Task TryAcquireMultipleHoldAsync_EmptySeats_ReturnsSuccess()
    {
        var store = CreateStore();

        var result = await store.TryAcquireMultipleHoldAsync(
            Guid.NewGuid(), [], Guid.NewGuid(), TimeSpan.FromSeconds(30));

        Assert.True(result.Success);
        Assert.Equal(0, result.AcquiredCount);
    }
}
