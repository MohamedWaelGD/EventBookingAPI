using EventApp.Contracts.Configuration;
using EventApp.Infrastructure.Caching;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IntegrationTests;

public class RedisSeatHoldFallbackTests
{
    [Fact]
    public async Task TryAcquireMultipleHoldAsync_RedisUnavailable_ReturnsSuccess()
    {
        var options = Options.Create(new RedisOptions
        {
            ConnectionString = string.Empty,
            BookingHoldKeyPrefix = "test:hold:",
            BookingHoldTtlSeconds = 60
        });

        var logger = new LoggerFactory().CreateLogger<RedisSeatHoldStore>();
        var store = new RedisSeatHoldStore(null, options, logger);

        var result = await store.TryAcquireMultipleHoldAsync(
            Guid.NewGuid(),
            new[] { Guid.NewGuid(), Guid.NewGuid() },
            Guid.NewGuid(),
            TimeSpan.FromSeconds(30));

        Assert.True(result.Success);
        Assert.Equal(2, result.AcquiredCount);
    }

    [Fact]
    public async Task ReleaseAllHoldAsync_RedisUnavailable_DoesNotThrow()
    {
        var options = Options.Create(new RedisOptions
        {
            ConnectionString = string.Empty,
            BookingHoldKeyPrefix = "test:hold:",
            BookingHoldTtlSeconds = 60
        });

        var logger = new LoggerFactory().CreateLogger<RedisSeatHoldStore>();
        var store = new RedisSeatHoldStore(null, options, logger);

        await store.ReleaseAllHoldAsync(
            Guid.NewGuid(),
            new[] { Guid.NewGuid(), Guid.NewGuid() },
            Guid.NewGuid());
    }
}
