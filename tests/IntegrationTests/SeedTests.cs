using Events.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace IntegrationTests;

[Collection("SqlServer")]
public class SeedTests
{
    private readonly SqlServerFixture _fixture;

    public SeedTests(SqlServerFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Seed_Identity_CreatesUsers()
    {
        using var db = _fixture.CreateIdentityDbContext();
        await db.Database.MigrateAsync();

        db.Users.AddRange(
            Identity.Domain.Entities.User.Create(Guid.NewGuid(), "Admin", "admin@test.com", "hash", "Admin"),
            Identity.Domain.Entities.User.Create(Guid.NewGuid(), "User", "user@test.com", "hash", "User"));
        await db.SaveChangesAsync();

        var users = await db.Users.AsNoTracking().ToListAsync();
        Assert.Equal(2, users.Count);
    }

    [Fact]
    public async Task Seed_Venues_CreatesVenueAndSeats()
    {
        using var db = _fixture.CreateVenuesDbContext();
        await db.Database.MigrateAsync();

        var venueId = Guid.NewGuid();
        db.Venues.Add(Venues.Domain.Entities.Venue.Create(venueId, "Test Hall", "123 Street"));
        db.Seats.AddRange(
            Venues.Domain.Entities.Seat.Create(Guid.NewGuid(), venueId, "A", "1", "1", "Regular"),
            Venues.Domain.Entities.Seat.Create(Guid.NewGuid(), venueId, "A", "1", "2", "VIP"));
        await db.SaveChangesAsync();

        Assert.Equal(1, await db.Venues.CountAsync());
        Assert.Equal(2, await db.Seats.CountAsync());
    }

    [Fact]
    public async Task Seed_Events_CreatesEvents()
    {
        using var db = _fixture.CreateEventsDbContext();
        await db.Database.MigrateAsync();

        var venueId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        db.Events.Add(Events.Domain.Entities.Event.Create(Guid.NewGuid(), venueId, "Concert", "Description", now.AddDays(30), now.AddDays(29), EventStatus.Published));
        await db.SaveChangesAsync();

        Assert.Equal(1, await db.Events.CountAsync());
    }

    [Fact]
    public async Task Seed_EventSeats_CreatesInventory()
    {
        using var db = _fixture.CreateBookingsDbContext();
        await db.Database.MigrateAsync();

        var eventId = Guid.NewGuid();
        var seatId = Guid.NewGuid();
        db.EventSeats.Add(Bookings.Domain.Entities.EventSeat.Create(Guid.NewGuid(), eventId, seatId, 50m, Bookings.Domain.Enums.EventSeatStatus.Available));
        await db.SaveChangesAsync();

        var seat = await db.EventSeats.AsNoTracking().FirstAsync();
        Assert.Equal(50m, seat.Price);
        Assert.Equal(Bookings.Domain.Enums.EventSeatStatus.Available, seat.Status);
    }
}
