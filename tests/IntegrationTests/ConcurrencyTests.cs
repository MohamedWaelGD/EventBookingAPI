using Bookings.Domain.Entities;
using Bookings.Domain.Enums;
using Bookings.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace IntegrationTests;

[Collection("SqlServer")]
public class ConcurrencyTests
{
    private readonly SqlServerFixture _fixture;

    public ConcurrencyTests(SqlServerFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task EventSeat_RowVersion_ConcurrentUpdate_Throws()
    {
        using var db = _fixture.CreateBookingsDbContext();
        await db.Database.MigrateAsync();

        var eventSeatId = Guid.NewGuid();
        var eventSeat = EventSeat.Create(eventSeatId, Guid.NewGuid(), Guid.NewGuid(), 50m, EventSeatStatus.Available);
        db.EventSeats.Add(eventSeat);
        await db.SaveChangesAsync();

        using var db2 = _fixture.CreateBookingsDbContext();
        var concurrent1 = await db.EventSeats.FirstAsync(e => e.Id == eventSeatId);
        var concurrent2 = await db2.EventSeats.FirstAsync(e => e.Id == eventSeatId);

        concurrent1.SetStatus(EventSeatStatus.Reserved);
        await db.SaveChangesAsync();

        concurrent2.SetStatus(EventSeatStatus.Blocked);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => db2.SaveChangesAsync());
    }

    [Fact]
    public async Task Booking_RowVersion_ConcurrentUpdate_Throws()
    {
        using var db = _fixture.CreateBookingsDbContext();
        await db.Database.MigrateAsync();

        var bookingId = Guid.NewGuid();
        var booking = Booking.Create(bookingId, Guid.NewGuid(), Guid.NewGuid(), BookingStatus.Pending);
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        using var db2 = _fixture.CreateBookingsDbContext();
        var concurrent1 = await db.Bookings.FirstAsync(b => b.Id == bookingId);
        var concurrent2 = await db2.Bookings.FirstAsync(b => b.Id == bookingId);

        concurrent1.SetStatus(BookingStatus.Confirmed);
        await db.SaveChangesAsync();

        concurrent2.SetStatus(BookingStatus.Cancelled);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => db2.SaveChangesAsync());
    }
}
