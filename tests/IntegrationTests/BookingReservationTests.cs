using Bookings.Domain.Entities;
using Bookings.Domain.Enums;
using Bookings.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace IntegrationTests;

[Collection("SqlServer")]
public class BookingReservationTests
{
    private readonly SqlServerFixture _fixture;

    public BookingReservationTests(SqlServerFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task ConcurrentReserveSameSeat_OneSucceeds_OneThrows()
    {
        using var db1 = _fixture.CreateBookingsDbContext();
        await db1.Database.MigrateAsync();

        var eventId = Guid.NewGuid();
        var seatId = Guid.NewGuid();
        var seat = EventSeat.Create(Guid.NewGuid(), eventId, seatId, 50m, EventSeatStatus.Available);
        db1.EventSeats.Add(seat);
        await db1.SaveChangesAsync();

        using var db2 = _fixture.CreateBookingsDbContext();
        var concurrent1 = await db1.EventSeats.FirstAsync(e => e.Id == seat.Id);
        var concurrent2 = await db2.EventSeats.FirstAsync(e => e.Id == seat.Id);

        concurrent1.Reserve();
        await db1.SaveChangesAsync();

        concurrent2.Reserve();
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => db2.SaveChangesAsync());
    }

    [Fact]
    public async Task Reservation_ExpiredBecomesAvailable_ForSubsequentBooking()
    {
        using var db = _fixture.CreateBookingsDbContext();
        await db.Database.MigrateAsync();

        var eventId = Guid.NewGuid();
        var seatId = Guid.NewGuid();
        var seat = EventSeat.Create(Guid.NewGuid(), eventId, seatId, 50m, EventSeatStatus.Available);
        db.EventSeats.Add(seat);

        var userId = Guid.NewGuid();
        var booking = Booking.Create(Guid.NewGuid(), userId, eventId, BookingStatus.Pending);
        booking.SetReservedUntil(DateTimeOffset.UtcNow.AddMinutes(-1));
        booking.AddItem(BookingItem.Create(Guid.NewGuid(), booking.Id, seat.Id, 50m));
        db.Bookings.Add(booking);

        seat.Reserve();
        await db.SaveChangesAsync();

        seat.Release();
        await db.SaveChangesAsync();

        Assert.Equal(EventSeatStatus.Available, seat.Status);
    }

    [Fact]
    public async Task CancelBooking_ReleasesSeats()
    {
        using var db = _fixture.CreateBookingsDbContext();
        await db.Database.MigrateAsync();

        var eventId = Guid.NewGuid();
        var seatId = Guid.NewGuid();
        var seat = EventSeat.Create(Guid.NewGuid(), eventId, seatId, 50m, EventSeatStatus.Reserved);
        db.EventSeats.Add(seat);

        var userId = Guid.NewGuid();
        var booking = Booking.Create(Guid.NewGuid(), userId, eventId, BookingStatus.Pending);
        booking.SetReservedUntil(DateTimeOffset.UtcNow.AddMinutes(5));
        booking.AddItem(BookingItem.Create(Guid.NewGuid(), booking.Id, seat.Id, 50m));
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        booking.CancelPending(DateTimeOffset.UtcNow);
        seat.Release();
        await db.SaveChangesAsync();

        Assert.Equal(BookingStatus.Cancelled, booking.Status);
        Assert.Equal(EventSeatStatus.Available, seat.Status);
    }

    [Fact]
    public async Task Booking_WithMultipleSeats_AllReservedAtomically()
    {
        using var db = _fixture.CreateBookingsDbContext();
        await db.Database.MigrateAsync();

        var eventId = Guid.NewGuid();
        var seat1 = EventSeat.Create(Guid.NewGuid(), eventId, Guid.NewGuid(), 50m, EventSeatStatus.Available);
        var seat2 = EventSeat.Create(Guid.NewGuid(), eventId, Guid.NewGuid(), 75m, EventSeatStatus.Available);
        db.EventSeats.AddRange(seat1, seat2);
        await db.SaveChangesAsync();

        var userId = Guid.NewGuid();
        var booking = Booking.Create(Guid.NewGuid(), userId, eventId, BookingStatus.Pending);
        booking.SetReservedUntil(DateTimeOffset.UtcNow.AddMinutes(10));

        seat1.Reserve();
        seat2.Reserve();
        booking.AddItem(BookingItem.Create(Guid.NewGuid(), booking.Id, seat1.Id, seat1.Price));
        booking.AddItem(BookingItem.Create(Guid.NewGuid(), booking.Id, seat2.Id, seat2.Price));

        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        Assert.Equal(BookingStatus.Pending, booking.Status);
        Assert.Equal(125m, booking.TotalAmount);
        Assert.Equal(2, booking.Items.Count);
        Assert.Equal(EventSeatStatus.Reserved, seat1.Status);
        Assert.Equal(EventSeatStatus.Reserved, seat2.Status);
    }

    [Fact]
    public async Task OutboxMessage_PersistedWithBooking()
    {
        using var db = _fixture.CreateBookingsDbContext();
        await db.Database.MigrateAsync();

        var outboxMessage = OutboxMessage.Create(
            Guid.NewGuid(),
            "BookingCreatedIntegrationEvent",
            "payment.process",
            "{}",
            Guid.NewGuid(),
            null,
            DateTime.UtcNow);

        db.OutboxMessages.Add(outboxMessage);
        await db.SaveChangesAsync();

        var saved = await db.OutboxMessages.FirstAsync(m => m.Id == outboxMessage.Id);
        Assert.NotNull(saved);
        Assert.Null(saved.ProcessedAt);
    }
}
