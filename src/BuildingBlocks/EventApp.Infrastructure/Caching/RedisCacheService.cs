using System.Text.Json;
using EventApp.Contracts.Abstractions;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace EventApp.Infrastructure.Caching;

public class RedisCacheService : IDistributedCache
{
    private readonly IConnectionMultiplexer? _connection;
    private readonly ILogger<RedisCacheService> _logger;

    public RedisCacheService(IConnectionMultiplexer? connection, ILogger<RedisCacheService> logger)
    {
        _connection = connection;
        _logger = logger;
    }

    public async Task<T?> GetAsync<T>(string key, CancellationToken ct = default)
    {
        if (_connection is null || !_connection.IsConnected)
            return default;

        try
        {
            var db = _connection.GetDatabase();
            var value = await db.StringGetAsync(key);
            if (value.IsNullOrEmpty)
                return default;

            return JsonSerializer.Deserialize<T>(value.ToString());
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis GET failed for key {CacheKey}", key);
            return default;
        }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? ttl = null, CancellationToken ct = default)
    {
        if (_connection is null || !_connection.IsConnected)
            return;

        try
        {
            var db = _connection.GetDatabase();
            var json = JsonSerializer.Serialize(value);
            if (ttl.HasValue)
                await db.StringSetAsync(key, json, ttl.Value);
            else
                await db.StringSetAsync(key, json);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis SET failed for key {CacheKey}", key);
        }
    }

    public async Task RemoveAsync(string key, CancellationToken ct = default)
    {
        if (_connection is null || !_connection.IsConnected)
            return;

        try
        {
            var db = _connection.GetDatabase();
            await db.KeyDeleteAsync(key);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis REMOVE failed for key {CacheKey}", key);
        }
    }
}
