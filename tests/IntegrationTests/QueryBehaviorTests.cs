using Bookings.Domain.Entities;
using Bookings.Domain.Enums;
using Bookings.Infrastructure.Persistence;
using Bookings.Infrastructure.Persistence.Queries;
using Events.Domain.Entities;
using Events.Domain.Enums;
using Events.Infrastructure.Persistence;
using Events.Infrastructure.Persistence.Queries;
using Microsoft.EntityFrameworkCore;

namespace IntegrationTests;

[Collection("SqlServer")]
public class QueryBehaviorTests
{
    private readonly SqlServerFixture _fixture;

    public QueryBehaviorTests(SqlServerFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task EventQuery_PublishedEvents_AreOrderedByStartsAt()
    {
        using var db = _fixture.CreateEventsDbContext();
        await db.Database.MigrateAsync();

        var venueId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        db.Events.AddRange(
            Event.Create(Guid.NewGuid(), venueId, "Event B", "Desc", now.AddDays(10), now.AddDays(9), EventStatus.Published),
            Event.Create(Guid.NewGuid(), venueId, "Event A", "Desc", now.AddDays(5), now.AddDays(4), EventStatus.Published),
            Event.Create(Guid.NewGuid(), venueId, "Event C", "Desc", now.AddDays(15), now.AddDays(14), EventStatus.Draft));
        await db.SaveChangesAsync();

        var service = new EventQueryService(db);
        var results = await service.GetPublishedEventsAsync();

        Assert.Equal(2, results.Count);
        Assert.Equal("Event A", results[0].Name);
        Assert.Equal("Event B", results[1].Name);
    }

    [Fact]
    public async Task EventQuery_Pagination_ReturnsCorrectPage()
    {
        using var db = _fixture.CreateEventsDbContext();
        await db.Database.MigrateAsync();

        var venueId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        for (int i = 0; i < 5; i++)
        {
            db.Events.Add(Event.Create(Guid.NewGuid(), venueId, $"Event {i}", "Desc", now.AddDays(i), now.AddDays(i - 1), EventStatus.Published));
        }
        await db.SaveChangesAsync();

        var service = new EventQueryService(db);
        var page1 = await service.GetPublishedEventsAsync(page: 1, pageSize: 2);
        var page2 = await service.GetPublishedEventsAsync(page: 2, pageSize: 2);

        Assert.Equal(2, page1.Count);
        Assert.Equal(2, page2.Count);
        Assert.DoesNotContain(page1, e => page2.Select(p => p.Id).Contains(e.Id));
    }

    [Fact]
    public async Task BookingQuery_UserBookings_AreOrderedByCreatedAtDesc()
    {
        using var db = _fixture.CreateBookingsDbContext();
        await db.Database.MigrateAsync();

        var userId = Guid.NewGuid();
        var eventId = Guid.NewGuid();
        var earlier = Booking.Create(Guid.NewGuid(), userId, eventId, BookingStatus.Pending);
        earlier.GetType().GetProperty("CreatedAt")!.SetValue(earlier, DateTimeOffset.UtcNow.AddDays(-1));
        var later = Booking.Create(Guid.NewGuid(), userId, eventId, BookingStatus.Confirmed);

        db.Bookings.AddRange(earlier, later);
        await db.SaveChangesAsync();

        var service = new BookingQueryService(db);
        var results = await service.GetUserBookingsAsync(userId);

        Assert.Equal(2, results.Count);
        Assert.Equal(results[0].CreatedAt, results[1].CreatedAt, precision: TimeSpan.FromSeconds(1));
        Assert.True(results[0].CreatedAt >= results[1].CreatedAt);
    }

    [Fact]
    public async Task BookingQuery_DetailIncludesItems()
    {
        using var db = _fixture.CreateBookingsDbContext();
        await db.Database.MigrateAsync();

        var bookingId = Guid.NewGuid();
        var eventSeatId = Guid.NewGuid();
        var booking = Booking.Create(bookingId, Guid.NewGuid(), Guid.NewGuid(), BookingStatus.Pending);
        booking.AddItem(BookingItem.Create(Guid.NewGuid(), bookingId, eventSeatId, 50m));
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        var service = new BookingQueryService(db);
        var detail = await service.GetBookingByIdAsync(bookingId);

        Assert.NotNull(detail);
        Assert.Single(detail.Items);
        Assert.Equal(50m, detail.Items[0].UnitPrice);
        Assert.Equal(50m, detail.TotalAmount);
    }
}
