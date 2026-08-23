using Bookings.Domain.Entities;
using Bookings.Domain.Enums;
using Events.Domain.Entities;
using Events.Domain.Enums;
using Identity.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Notifications.Domain.Entities;
using Notifications.Domain.Enums;
using Payments.Domain.Entities;
using Payments.Domain.Enums;
using Venues.Domain.Entities;

namespace IntegrationTests;

[Collection("SqlServer")]
public class ConstraintTests
{
    private readonly SqlServerFixture _fixture;

    public ConstraintTests(SqlServerFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Users_Email_IsUnique()
    {
        using var db = _fixture.CreateIdentityDbContext();
        await db.Database.MigrateAsync();

        db.Users.Add(User.Create(Guid.NewGuid(), "User1", "unique@example.com", "hash", "User"));
        await db.SaveChangesAsync();

        db.Users.Add(User.Create(Guid.NewGuid(), "User2", "unique@example.com", "hash", "User"));
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Seats_VenueIdSectionRowNumber_IsUnique()
    {
        using var db = _fixture.CreateVenuesDbContext();
        await db.Database.MigrateAsync();

        var venueId = Guid.NewGuid();
        db.Seats.Add(Seat.Create(Guid.NewGuid(), venueId, "A", "1", "1", "Regular"));
        await db.SaveChangesAsync();

        db.Seats.Add(Seat.Create(Guid.NewGuid(), venueId, "A", "1", "1", "VIP"));
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task EventSeats_EventIdSeatId_IsUnique()
    {
        using var db = _fixture.CreateBookingsDbContext();
        await db.Database.MigrateAsync();

        var eventId = Guid.NewGuid();
        var seatId = Guid.NewGuid();
        db.EventSeats.Add(EventSeat.Create(Guid.NewGuid(), eventId, seatId, 50m, EventSeatStatus.Available));
        await db.SaveChangesAsync();

        db.EventSeats.Add(EventSeat.Create(Guid.NewGuid(), eventId, seatId, 75m, EventSeatStatus.Available));
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Payments_IdempotencyKey_IsUnique()
    {
        using var db = _fixture.CreatePaymentsDbContext();
        await db.Database.MigrateAsync();

        db.Payments.Add(Payment.Create(Guid.NewGuid(), Guid.NewGuid(), 100m, PaymentStatus.Pending, "ref1", "idem-key-1"));
        await db.SaveChangesAsync();

        db.Payments.Add(Payment.Create(Guid.NewGuid(), Guid.NewGuid(), 100m, PaymentStatus.Pending, "ref2", "idem-key-1"));
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task BookingItems_BookingIdEventSeatId_IsUnique()
    {
        using var db = _fixture.CreateBookingsDbContext();
        await db.Database.MigrateAsync();

        var bookingId = Guid.NewGuid();
        var eventSeatId = Guid.NewGuid();

        var booking = Bookings.Domain.Entities.Booking.Create(bookingId, Guid.NewGuid(), Guid.NewGuid(), BookingStatus.Pending);
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        db.BookingItems.Add(BookingItem.Create(Guid.NewGuid(), bookingId, eventSeatId, 50m));
        await db.SaveChangesAsync();

        db.BookingItems.Add(BookingItem.Create(Guid.NewGuid(), bookingId, eventSeatId, 50m));
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
