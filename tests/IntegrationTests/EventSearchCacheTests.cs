using EventApp.Contracts.Abstractions;
using EventApp.Contracts.Caching;
using EventApp.Contracts.Configuration;
using EventApp.Infrastructure.Caching;
using Events.Application.DTOs;
using Events.Domain.Entities;
using Events.Domain.Enums;
using Events.Infrastructure.Persistence;
using Events.Infrastructure.Persistence.Queries;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace IntegrationTests;

public class EventSearchCacheTests : IAsyncLifetime
{
    private readonly SqlServerFixture _sqlFixture;
    private readonly RedisFixture _redisFixture;
    private IConnectionMultiplexer? _connection;

    public EventSearchCacheTests(SqlServerFixture sqlFixture, RedisFixture redisFixture)
    {
        _sqlFixture = sqlFixture;
        _redisFixture = redisFixture;
    }

    public async Task InitializeAsync()
    {
        _connection = await ConnectionMultiplexer.ConnectAsync(_redisFixture.ConnectionString);
    }

    public async Task DisposeAsync()
    {
        if (_connection is not null)
            await _connection.DisposeAsync();
    }

    [Fact]
    public async Task GetEventDetail_CachesResult_OnSecondCall()
    {
        using var db = _sqlFixture.CreateEventsDbContext();
        await db.Database.MigrateAsync();

        var eventId = Guid.NewGuid();
        var venueId = Guid.NewGuid();
        db.Events.Add(Event.Create(eventId, venueId, "Cached Event", "Desc",
            DateTimeOffset.UtcNow.AddDays(10), DateTimeOffset.UtcNow.AddDays(9), EventStatus.Published));
        await db.SaveChangesAsync();

        var cache = new RedisCacheService(_connection!, new LoggerFactory().CreateLogger<RedisCacheService>());
        var options = Options.Create(new RedisOptions { ConnectionString = _redisFixture.ConnectionString, EventDetailTtlSeconds = 300 });
        var service = new EventSearchService(db, cache, options);

        var first = await service.GetEventDetailAsync(eventId);
        Assert.NotNull(first);

        db.Events.Remove(db.Events.First(e => e.Id == eventId));
        await db.SaveChangesAsync();

        var second = await service.GetEventDetailAsync(eventId);
        Assert.NotNull(second);
        Assert.Equal("Cached Event", second.Name);
    }

    [Fact]
    public async Task SearchPublishedEvents_CachesResult()
    {
        using var db = _sqlFixture.CreateEventsDbContext();
        await db.Database.MigrateAsync();

        var venueId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        db.Events.Add(Event.Create(Guid.NewGuid(), venueId, "Searchable Event", "Desc",
            now.AddDays(10), now.AddDays(9), EventStatus.Published));
        await db.SaveChangesAsync();

        var cache = new RedisCacheService(_connection!, new LoggerFactory().CreateLogger<RedisCacheService>());
        var options = Options.Create(new RedisOptions { ConnectionString = _redisFixture.ConnectionString, EventSearchTtlSeconds = 300 });
        var service = new EventSearchService(db, cache, options);

        var first = await service.SearchPublishedEventsAsync(null, null, null, null, "startsAt", "asc", 1, 20);
        Assert.Single(first.Items);

        db.Events.RemoveRange(db.Events.ToList());
        await db.SaveChangesAsync();

        var second = await service.SearchPublishedEventsAsync(null, null, null, null, "startsAt", "asc", 1, 20);
        Assert.Single(second.Items);
    }

    [Fact]
    public async Task EventDetail_CacheInvalidatedOnRemove()
    {
        using var db = _sqlFixture.CreateEventsDbContext();
        await db.Database.MigrateAsync();

        var eventId = Guid.NewGuid();
        var venueId = Guid.NewGuid();
        db.Events.Add(Event.Create(eventId, venueId, "Original Name", "Desc",
            DateTimeOffset.UtcNow.AddDays(10), DateTimeOffset.UtcNow.AddDays(9), EventStatus.Published));
        await db.SaveChangesAsync();

        var cache = new RedisCacheService(_connection!, new LoggerFactory().CreateLogger<RedisCacheService>());
        var options = Options.Create(new RedisOptions { ConnectionString = _redisFixture.ConnectionString, EventDetailTtlSeconds = 300 });
        var service = new EventSearchService(db, cache, options);

        var first = await service.GetEventDetailAsync(eventId);
        Assert.Equal("Original Name", first!.Name);

        await cache.RemoveAsync(CacheKeys.EventDetail(eventId));

        var cached = await cache.GetAsync<EventDetailDto>(CacheKeys.EventDetail(eventId));
        Assert.Null(cached);
    }
}
