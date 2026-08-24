using EventApp.Contracts.Abstractions;
using EventApp.Contracts.Caching;
using EventApp.Contracts.Configuration;
using EventApp.Infrastructure.Caching;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace IntegrationTests;

[Collection("Redis")]
public class RedisCacheTests : IAsyncLifetime
{
    private readonly RedisFixture _fixture;
    private IConnectionMultiplexer? _connection;
    private RedisCacheService? _cache;

    public RedisCacheTests(RedisFixture fixture) => _fixture = fixture;

    public async Task InitializeAsync()
    {
        _connection = await ConnectionMultiplexer.ConnectAsync(_fixture.ConnectionString);
        _cache = new RedisCacheService(_connection, new Logger<RedisCacheService>(new LoggerFactory()));
    }

    public async Task DisposeAsync()
    {
        if (_connection is not null)
            await _connection.DisposeAsync();
    }

    [Fact]
    public async Task GetAsync_ReturnsDefault_WhenKeyDoesNotExist()
    {
        var result = await _cache!.GetAsync<string>("nonexistent:key");
        Assert.Null(result);
    }

    [Fact]
    public async Task SetAsync_ThenGetAsync_ReturnsValue()
    {
        var testValue = new TestCacheValue("hello", 42);
        await _cache!.SetAsync("test:key:1", testValue, TimeSpan.FromMinutes(5));

        var result = await _cache.GetAsync<TestCacheValue>("test:key:1");

        Assert.NotNull(result);
        Assert.Equal("hello", result.Name);
        Assert.Equal(42, result.Count);
    }

    [Fact]
    public async Task RemoveAsync_ClearsValue()
    {
        await _cache!.SetAsync("test:remove:1", new TestCacheValue("data", 1), TimeSpan.FromMinutes(5));
        await _cache.RemoveAsync("test:remove:1");

        var result = await _cache.GetAsync<TestCacheValue>("test:remove:1");
        Assert.Null(result);
    }

    [Fact]
    public async Task GetAsync_ReturnsDefault_WhenRedisDisconnected()
    {
        var disconnectedCache = new RedisCacheService(null!, new Logger<RedisCacheService>(new LoggerFactory()));

        var result = await disconnectedCache.GetAsync<string>("any:key");
        Assert.Null(result);
    }

    [Fact]
    public async Task SetAsync_DoesNotThrow_WhenRedisDisconnected()
    {
        var disconnectedCache = new RedisCacheService(null!, new Logger<RedisCacheService>(new LoggerFactory()));

        await disconnectedCache.SetAsync("any:key", new TestCacheValue("data", 1), TimeSpan.FromMinutes(5));
    }

    [Fact]
    public async Task RemoveAsync_DoesNotThrow_WhenRedisDisconnected()
    {
        var disconnectedCache = new RedisCacheService(null!, new Logger<RedisCacheService>(new LoggerFactory()));

        await disconnectedCache.RemoveAsync("any:key");
    }

    [Fact]
    public async Task SetAsync_WithExpiredTtl_ReturnsDefault()
    {
        await _cache!.SetAsync("test:ttl:1", new TestCacheValue("expires", 1), TimeSpan.FromMilliseconds(50));

        await Task.Delay(100);

        var result = await _cache.GetAsync<TestCacheValue>("test:ttl:1");
        Assert.Null(result);
    }

    [Fact]
    public async Task CacheKeys_EventDetail_FormatsCorrectly()
    {
        var id = Guid.NewGuid();
        Assert.Equal($"event:detail:{id}", CacheKeys.EventDetail(id));
    }

    [Fact]
    public async Task CacheKeys_Availability_FormatsCorrectly()
    {
        var id = Guid.NewGuid();
        Assert.Equal($"booking:availability:{id}", CacheKeys.Availability(id));
    }

    private record TestCacheValue(string Name, int Count);
}
