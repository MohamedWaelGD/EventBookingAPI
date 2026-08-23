using Bookings.Domain.Entities;
using Bookings.Domain.Enums;
using Bookings.Infrastructure.Persistence;
using Events.Domain.Entities;
using Events.Domain.Enums;
using Events.Infrastructure.Persistence;
using Identity.Application.Abstractions;
using Identity.Domain.Entities;
using Identity.Infrastructure.Persistence;
using Venues.Domain.Entities;
using Venues.Infrastructure.Persistence;

namespace EventApp.Api.Seeding;

public static class DevelopmentSeedData
{
    private static readonly Guid AdminUserId = Guid.Parse("50000000-0000-0000-0000-000000000001");
    private static readonly Guid RegularUserId = Guid.Parse("50000000-0000-0000-0000-000000000002");
    private static readonly Guid VenueId = Guid.Parse("10000000-0000-0000-0000-000000000001");
    private static readonly Guid Seat1Id = Guid.Parse("20000000-0000-0000-0000-000000000001");
    private static readonly Guid Seat2Id = Guid.Parse("20000000-0000-0000-0000-000000000002");
    private static readonly Guid Seat3Id = Guid.Parse("20000000-0000-0000-0000-000000000003");
    private static readonly Guid DraftEventId = Guid.Parse("30000000-0000-0000-0000-000000000001");
    private static readonly Guid PublishedEventId = Guid.Parse("30000000-0000-0000-0000-000000000002");
    private static readonly Guid EventSeat1Id = Guid.Parse("40000000-0000-0000-0000-000000000001");
    private static readonly Guid EventSeat2Id = Guid.Parse("40000000-0000-0000-0000-000000000002");
    private static readonly Guid EventSeat3Id = Guid.Parse("40000000-0000-0000-0000-000000000003");

    private const string AdminEmail = "admin@eventapp.dev";
    private const string UserEmail = "user@eventapp.dev";
    private const string DefaultPassword = "Password123!";

    public static async Task SeedAsync(
        VenuesDbContext venuesDb,
        EventsDbContext eventsDb,
        BookingsDbContext bookingsDb,
        IdentityDbContext identityDb)
    {
        var passwordHasher = new Identity.Infrastructure.Services.PasswordHasher();

        await SeedIdentityAsync(identityDb, passwordHasher);
        await SeedVenuesAsync(venuesDb);
        await SeedEventsAsync(eventsDb);
        await SeedBookingsAsync(bookingsDb);
    }

    private static async Task SeedIdentityAsync(IdentityDbContext db, IPasswordHasher passwordHasher)
    {
        if (await db.Users.FindAsync(AdminUserId) is not null) return;

        var adminHash = passwordHasher.Hash(DefaultPassword);
        var userHash = passwordHasher.Hash(DefaultPassword);

        db.Users.AddRange(
            User.Create(AdminUserId, "Admin User", AdminEmail, adminHash, "Admin"),
            User.Create(RegularUserId, "Regular User", UserEmail, userHash, "User"));
        await db.SaveChangesAsync();
    }

    private static async Task SeedVenuesAsync(VenuesDbContext db)
    {
        if (await db.Venues.FindAsync(VenueId) is not null) return;

        var venue = Venue.Create(VenueId, "Grand Theater", "123 Main Street, City Center");
        db.Venues.Add(venue);

        db.Seats.AddRange(
            Seat.Create(Seat1Id, VenueId, "A", "1", "1", "Regular"),
            Seat.Create(Seat2Id, VenueId, "A", "1", "2", "Regular"),
            Seat.Create(Seat3Id, VenueId, "A", "1", "3", "VIP"));
        await db.SaveChangesAsync();
    }

    private static async Task SeedEventsAsync(EventsDbContext db)
    {
        if (await db.Events.FindAsync(PublishedEventId) is not null) return;

        var now = DateTimeOffset.UtcNow;
        db.Events.AddRange(
            Event.Create(DraftEventId, VenueId, "Draft Concert", "A concert in draft status", now.AddDays(30), now.AddDays(29), EventStatus.Draft),
            Event.Create(PublishedEventId, VenueId, "Summer Music Festival", "An amazing summer music festival", now.AddDays(60), now.AddDays(55), EventStatus.Published));
        await db.SaveChangesAsync();
    }

    private static async Task SeedBookingsAsync(BookingsDbContext db)
    {
        if (await db.EventSeats.FindAsync(EventSeat1Id) is not null) return;

        db.EventSeats.AddRange(
            EventSeat.Create(EventSeat1Id, PublishedEventId, Seat1Id, 50.00m, EventSeatStatus.Available),
            EventSeat.Create(EventSeat2Id, PublishedEventId, Seat2Id, 50.00m, EventSeatStatus.Available),
            EventSeat.Create(EventSeat3Id, PublishedEventId, Seat3Id, 120.00m, EventSeatStatus.Available));
        await db.SaveChangesAsync();
    }
}
