using EventApp.Contracts.Abstractions;
using EventApp.Contracts.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace EventApp.Infrastructure.Caching;

public sealed class RedisSeatHoldStore : ISeatHoldStore
{
    private readonly IConnectionMultiplexer? _connection;
    private readonly RedisOptions _options;
    private readonly ILogger<RedisSeatHoldStore> _logger;

    private const string AcquireMultipleScript = @"
local keys = KEYS
local ttlSeconds = tonumber(ARGV[1])
local bookingId = ARGV[2]

local acquired = {}
local alreadyHeld = {}

for i = 1, #keys do
    local existing = redis.call('GET', keys[i])
    if existing == false or existing == nil then
        redis.call('SETEX', keys[i], ttlSeconds, bookingId)
        table.insert(acquired, keys[i])
    else
        table.insert(alreadyHeld, keys[i])
    end
end

if #alreadyHeld > 0 then
    for _, key in ipairs(acquired) do
        redis.call('DEL', key)
    end
    return {0, alreadyHeld}
end

return {1, {}}
";

    private const string ReleaseAllScript = @"
local keys = KEYS
local bookingId = ARGV[1]
local released = 0

for i = 1, #keys do
    local current = redis.call('GET', keys[i])
    if current == bookingId then
        redis.call('DEL', keys[i])
        released = released + 1
    end
end

return released
";

    public RedisSeatHoldStore(
        IConnectionMultiplexer? connection,
        IOptions<RedisOptions> options,
        ILogger<RedisSeatHoldStore> logger)
    {
        _connection = connection;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<SeatHoldResult> TryAcquireMultipleHoldAsync(
        Guid eventId,
        IReadOnlyList<Guid> eventSeatIds,
        Guid bookingId,
        TimeSpan ttl,
        CancellationToken ct = default)
    {
        if (eventSeatIds.Count == 0)
        {
            return new SeatHoldResult { Success = true, AcquiredCount = 0 };
        }

        if (_connection is null || !_connection.IsConnected)
        {
            _logger.LogWarning(
                "Redis unavailable while acquiring holds for {Count} seats; deferring to SQL authority",
                eventSeatIds.Count);
            return new SeatHoldResult
            {
                Success = true,
                AcquiredCount = eventSeatIds.Count,
                AlreadyHeldSeatIds = []
            };
        }

        try
        {
            var db = _connection.GetDatabase();
            var keys = eventSeatIds.Select(id => (RedisKey)HoldKey(eventId, id)).ToArray();
            var ttlSeconds = (int)ttl.TotalSeconds;
            var bookingIdStr = bookingId.ToString();

            var rawResult = await db.ScriptEvaluateAsync(
                AcquireMultipleScript,
                keys,
                [ttlSeconds, bookingIdStr]);

            var result = (RedisResult[])rawResult;
            var success = (int)result[0] == 1;

            if (success)
            {
                _logger.LogDebug(
                    "Redis holds acquired for {Count} seats by Booking {BookingId}",
                    eventSeatIds.Count,
                    bookingId);
                return new SeatHoldResult
                {
                    Success = true,
                    AcquiredCount = eventSeatIds.Count,
                    AlreadyHeldSeatIds = []
                };
            }

            var alreadyHeld = (RedisResult[])result[1];
            var alreadyHeldIds = new List<Guid>();
            foreach (var value in alreadyHeld)
            {
                var key = value.ToString();
                if (TryParseEventSeatId(key, eventId, out var seatId))
                {
                    alreadyHeldIds.Add(seatId);
                }
            }

            _logger.LogDebug(
                "Redis holds rejected for Booking {BookingId}: {Count} seats already held by others",
                bookingId,
                alreadyHeldIds.Count);

            return new SeatHoldResult
            {
                Success = false,
                AcquiredCount = 0,
                AlreadyHeldSeatIds = alreadyHeldIds
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis hold acquisition failed; deferring to SQL authority");
            return new SeatHoldResult
            {
                Success = true,
                AcquiredCount = eventSeatIds.Count,
                AlreadyHeldSeatIds = []
            };
        }
    }

    public async Task ReleaseAllHoldAsync(
        Guid eventId,
        IReadOnlyList<Guid> eventSeatIds,
        Guid bookingId,
        CancellationToken ct = default)
    {
        if (eventSeatIds.Count == 0)
            return;

        if (_connection is null || !_connection.IsConnected)
        {
            _logger.LogWarning(
                "Redis unavailable while releasing holds for Booking {BookingId}",
                bookingId);
            return;
        }

        try
        {
            var db = _connection.GetDatabase();
            var keys = eventSeatIds.Select(id => (RedisKey)HoldKey(eventId, id)).ToArray();

            var released = (int)await db.ScriptEvaluateAsync(
                ReleaseAllScript,
                keys,
                [bookingId.ToString()]);

            _logger.LogDebug(
                "Redis holds released for Booking {BookingId}: {Released}/{Total}",
                bookingId,
                released,
                eventSeatIds.Count);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Redis hold release failed for Booking {BookingId}",
                bookingId);
        }
    }

    private string HoldKey(Guid eventId, Guid eventSeatId)
        => $"{_options.BookingHoldKeyPrefix}{eventId}:{eventSeatId}";

    private static bool TryParseEventSeatId(string key, Guid eventId, out Guid eventSeatId)
    {
        eventSeatId = Guid.Empty;
        var prefix = $"booking:hold:{eventId}:";
        if (!key.StartsWith(prefix, StringComparison.Ordinal))
            return false;
        return Guid.TryParse(key[prefix.Length..], out eventSeatId);
    }
}
