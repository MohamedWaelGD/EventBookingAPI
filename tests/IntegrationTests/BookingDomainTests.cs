using Bookings.Domain.Entities;
using Bookings.Domain.Enums;

namespace IntegrationTests;

public class BookingDomainTests
{
    [Fact]
    public void EventSeat_Reserve_FromAvailable_Succeeds()
    {
        var seat = EventSeat.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 50m, EventSeatStatus.Available);
        seat.Reserve();
        Assert.Equal(EventSeatStatus.Reserved, seat.Status);
    }

    [Fact]
    public void EventSeat_Reserve_FromReserved_Throws()
    {
        var seat = EventSeat.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 50m, EventSeatStatus.Reserved);
        Assert.Throws<EventApp.SharedKernel.ConflictException>(() => seat.Reserve());
    }

    [Fact]
    public void EventSeat_Release_FromReserved_Succeeds()
    {
        var seat = EventSeat.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 50m, EventSeatStatus.Reserved);
        seat.Release();
        Assert.Equal(EventSeatStatus.Available, seat.Status);
    }

    [Fact]
    public void EventSeat_Release_FromAvailable_DoesNothing()
    {
        var seat = EventSeat.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 50m, EventSeatStatus.Available);
        seat.Release();
        Assert.Equal(EventSeatStatus.Available, seat.Status);
    }

    [Fact]
    public void Booking_CancelPending_Active_SetsCancelled()
    {
        var booking = Booking.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), BookingStatus.Pending);
        booking.SetReservedUntil(DateTimeOffset.UtcNow.AddMinutes(5));
        booking.CancelPending(DateTimeOffset.UtcNow);
        Assert.Equal(BookingStatus.Cancelled, booking.Status);
    }

    [Fact]
    public void Booking_CancelPending_Expired_SetsExpired()
    {
        var booking = Booking.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), BookingStatus.Pending);
        booking.SetReservedUntil(DateTimeOffset.UtcNow.AddMinutes(-1));
        booking.CancelPending(DateTimeOffset.UtcNow);
        Assert.Equal(BookingStatus.Expired, booking.Status);
    }

    [Fact]
    public void Booking_CancelPending_Confirmed_Throws()
    {
        var booking = Booking.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), BookingStatus.Confirmed);
        booking.SetReservedUntil(DateTimeOffset.UtcNow.AddMinutes(5));
        Assert.Throws<EventApp.SharedKernel.ConflictException>(() => booking.CancelPending(DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Booking_ExpirePending_ExpiredPending_SetsExpired()
    {
        var booking = Booking.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), BookingStatus.Pending);
        booking.SetReservedUntil(DateTimeOffset.UtcNow.AddMinutes(-1));
        booking.ExpirePending(DateTimeOffset.UtcNow);
        Assert.Equal(BookingStatus.Expired, booking.Status);
    }

    [Fact]
    public void Booking_ExpirePending_ActivePending_DoesNothing()
    {
        var booking = Booking.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), BookingStatus.Pending);
        booking.SetReservedUntil(DateTimeOffset.UtcNow.AddMinutes(5));
        booking.ExpirePending(DateTimeOffset.UtcNow);
        Assert.Equal(BookingStatus.Pending, booking.Status);
    }

    [Fact]
    public void Booking_ExpirePending_AlreadyExpired_DoesNothing()
    {
        var booking = Booking.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), BookingStatus.Expired);
        booking.SetReservedUntil(DateTimeOffset.UtcNow.AddMinutes(-1));
        booking.ExpirePending(DateTimeOffset.UtcNow);
        Assert.Equal(BookingStatus.Expired, booking.Status);
    }

    [Fact]
    public void Booking_TotalAmount_CalculatedFromItems()
    {
        var booking = Booking.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), BookingStatus.Pending);
        booking.AddItem(BookingItem.Create(Guid.NewGuid(), booking.Id, Guid.NewGuid(), 50m));
        booking.AddItem(BookingItem.Create(Guid.NewGuid(), booking.Id, Guid.NewGuid(), 75m));
        Assert.Equal(125m, booking.TotalAmount);
    }
}
