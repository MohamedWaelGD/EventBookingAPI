using Bookings.Domain.Entities;
using Bookings.Domain.Enums;
using EventApp.SharedKernel;

namespace UnitTests;

public class BookingDomainTests
{
    [Fact]
    public void Create_SetsAllPropertiesAndPendingStatus()
    {
        var userId = Guid.NewGuid();
        var eventId = Guid.NewGuid();

        var booking = Booking.Create(Guid.NewGuid(), userId, eventId, BookingStatus.Pending);

        Assert.Equal(userId, booking.UserId);
        Assert.Equal(eventId, booking.EventId);
        Assert.Equal(BookingStatus.Pending, booking.Status);
        Assert.Equal(0m, booking.TotalAmount);
        Assert.NotEqual(default, booking.CreatedAt);
    }

    [Fact]
    public void AddItem_IncreasesTotalAmount()
    {
        var booking = Booking.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), BookingStatus.Pending);
        var item1 = BookingItem.Create(Guid.NewGuid(), booking.Id, Guid.NewGuid(), 50m);
        var item2 = BookingItem.Create(Guid.NewGuid(), booking.Id, Guid.NewGuid(), 75m);

        booking.AddItem(item1);
        booking.AddItem(item2);

        Assert.Equal(125m, booking.TotalAmount);
        Assert.Equal(2, booking.Items.Count);
    }

    [Fact]
    public void SetStatus_UpdatesStatusAndUpdatedAt()
    {
        var booking = Booking.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), BookingStatus.Pending);
        var originalUpdatedAt = booking.UpdatedAt;
        Thread.Sleep(10);

        booking.SetStatus(BookingStatus.Confirmed);

        Assert.Equal(BookingStatus.Confirmed, booking.Status);
        Assert.True(booking.UpdatedAt > originalUpdatedAt);
    }

    [Fact]
    public void SetReservedUntil_SetsReservationExpiry()
    {
        var booking = Booking.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), BookingStatus.Pending);
        var until = DateTimeOffset.UtcNow.AddMinutes(10);

        booking.SetReservedUntil(until);

        Assert.Equal(until, booking.ReservedUntil);
    }

    [Fact]
    public void CancelPending_PendingAndNotExpired_SetsCancelled()
    {
        var booking = Booking.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), BookingStatus.Pending);
        booking.SetReservedUntil(DateTimeOffset.UtcNow.AddMinutes(5));

        booking.CancelPending(DateTimeOffset.UtcNow);

        Assert.Equal(BookingStatus.Cancelled, booking.Status);
    }

    [Fact]
    public void CancelPending_PendingButExpired_SetsExpired()
    {
        var booking = Booking.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), BookingStatus.Pending);
        booking.SetReservedUntil(DateTimeOffset.UtcNow.AddMinutes(-1));

        booking.CancelPending(DateTimeOffset.UtcNow);

        Assert.Equal(BookingStatus.Expired, booking.Status);
    }

    [Theory]
    [InlineData(BookingStatus.Confirmed)]
    [InlineData(BookingStatus.Expired)]
    [InlineData(BookingStatus.Cancelled)]
    [InlineData(BookingStatus.PaymentFailed)]
    public void CancelPending_NonPendingStatus_Throws(BookingStatus status)
    {
        var booking = Booking.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), status);
        booking.SetReservedUntil(DateTimeOffset.UtcNow.AddMinutes(5));

        Assert.Throws<ConflictException>(() => booking.CancelPending(DateTimeOffset.UtcNow));
    }

    [Fact]
    public void ExpirePending_PendingAndExpired_SetsExpired()
    {
        var booking = Booking.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), BookingStatus.Pending);
        booking.SetReservedUntil(DateTimeOffset.UtcNow.AddMinutes(-1));

        booking.ExpirePending(DateTimeOffset.UtcNow);

        Assert.Equal(BookingStatus.Expired, booking.Status);
    }

    [Fact]
    public void ExpirePending_PendingButNotExpired_DoesNothing()
    {
        var booking = Booking.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), BookingStatus.Pending);
        booking.SetReservedUntil(DateTimeOffset.UtcNow.AddMinutes(5));

        booking.ExpirePending(DateTimeOffset.UtcNow);

        Assert.Equal(BookingStatus.Pending, booking.Status);
    }

    [Fact]
    public void ExpirePending_NoReservedUntil_DoesNothing()
    {
        var booking = Booking.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), BookingStatus.Pending);

        booking.ExpirePending(DateTimeOffset.UtcNow);

        Assert.Equal(BookingStatus.Pending, booking.Status);
    }

    [Fact]
    public void ExpirePending_NonPending_DoesNothing()
    {
        var booking = Booking.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), BookingStatus.Confirmed);
        booking.SetReservedUntil(DateTimeOffset.UtcNow.AddMinutes(-1));

        booking.ExpirePending(DateTimeOffset.UtcNow);

        Assert.Equal(BookingStatus.Confirmed, booking.Status);
    }
}

public class BookingItemDomainTests
{
    [Fact]
    public void Create_SetsAllProperties()
    {
        var bookingId = Guid.NewGuid();
        var eventSeatId = Guid.NewGuid();

        var item = BookingItem.Create(Guid.NewGuid(), bookingId, eventSeatId, 99.50m);

        Assert.Equal(bookingId, item.BookingId);
        Assert.Equal(eventSeatId, item.EventSeatId);
        Assert.Equal(99.50m, item.UnitPrice);
    }
}

public class EventSeatDomainTests
{
    [Fact]
    public void Create_SetsAllProperties()
    {
        var eventId = Guid.NewGuid();
        var seatId = Guid.NewGuid();

        var eventSeat = EventSeat.Create(Guid.NewGuid(), eventId, seatId, 50m, EventSeatStatus.Available);

        Assert.Equal(eventId, eventSeat.EventId);
        Assert.Equal(seatId, eventSeat.SeatId);
        Assert.Equal(50m, eventSeat.Price);
        Assert.Equal(EventSeatStatus.Available, eventSeat.Status);
    }

    [Fact]
    public void Reserve_AvailableSeat_SetsReserved()
    {
        var eventSeat = EventSeat.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 50m, EventSeatStatus.Available);

        eventSeat.Reserve();

        Assert.Equal(EventSeatStatus.Reserved, eventSeat.Status);
    }

    [Theory]
    [InlineData(EventSeatStatus.Reserved)]
    [InlineData(EventSeatStatus.Booked)]
    [InlineData(EventSeatStatus.Blocked)]
    public void Reserve_NonAvailable_Throws(EventSeatStatus status)
    {
        var eventSeat = EventSeat.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 50m, status);

        Assert.Throws<ConflictException>(() => eventSeat.Reserve());
    }

    [Fact]
    public void Release_ReservedSeat_SetsAvailable()
    {
        var eventSeat = EventSeat.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 50m, EventSeatStatus.Reserved);

        eventSeat.Release();

        Assert.Equal(EventSeatStatus.Available, eventSeat.Status);
    }

    [Theory]
    [InlineData(EventSeatStatus.Available)]
    [InlineData(EventSeatStatus.Booked)]
    [InlineData(EventSeatStatus.Blocked)]
    public void Release_NonReserved_DoesNothing(EventSeatStatus status)
    {
        var eventSeat = EventSeat.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 50m, status);

        eventSeat.Release();

        Assert.Equal(status, eventSeat.Status);
    }

    [Fact]
    public void SetStatus_UpdatesStatus()
    {
        var eventSeat = EventSeat.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 50m, EventSeatStatus.Available);

        eventSeat.SetStatus(EventSeatStatus.Booked);

        Assert.Equal(EventSeatStatus.Booked, eventSeat.Status);
    }
}

public class OutboxMessageDomainTests
{
    [Fact]
    public void Create_SetsAllProperties()
    {
        var occurredAt = DateTime.UtcNow;
        var messageId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();
        var msg = OutboxMessage.Create(
            Guid.NewGuid(), "BookingCreated", "payment.process", "{}", messageId, correlationId, occurredAt);

        Assert.Equal("BookingCreated", msg.EventType);
        Assert.Equal("payment.process", msg.RoutingKey);
        Assert.Equal("{}", msg.Payload);
        Assert.Equal(messageId, msg.MessageId);
        Assert.Equal(correlationId, msg.CorrelationId);
        Assert.Equal(occurredAt, msg.OccurredAt);
        Assert.Null(msg.ProcessedAt);
        Assert.Equal(0, msg.Attempts);
        Assert.Null(msg.LastError);
    }

    [Fact]
    public void MarkPublished_SetsProcessedAt()
    {
        var msg = OutboxMessage.Create(
            Guid.NewGuid(), "Type", "routing.key", "{}", Guid.NewGuid(), null, DateTime.UtcNow);

        msg.MarkPublished();

        Assert.NotNull(msg.ProcessedAt);
    }

    [Fact]
    public void MarkFailed_IncrementsAttemptsAndSetsError()
    {
        var msg = OutboxMessage.Create(
            Guid.NewGuid(), "Type", "routing.key", "{}", Guid.NewGuid(), null, DateTime.UtcNow);

        msg.MarkFailed("network timeout", maxAttempts: 3, baseDelay: TimeSpan.FromSeconds(10));

        Assert.Equal("network timeout", msg.LastError);
        Assert.Equal(1, msg.Attempts);

        msg.MarkFailed("still failing", maxAttempts: 3, baseDelay: TimeSpan.FromSeconds(10));

        Assert.Equal(2, msg.Attempts);
    }

    [Fact]
    public void ClaimLease_SetsLeaseTokenAndExpiry()
    {
        var msg = OutboxMessage.Create(
            Guid.NewGuid(), "Type", "routing.key", "{}", Guid.NewGuid(), null, DateTime.UtcNow);
        var leaseToken = Guid.NewGuid();
        var before = DateTime.UtcNow;

        msg.ClaimLease(leaseToken, TimeSpan.FromMinutes(5));

        Assert.Equal(leaseToken, msg.LeaseToken);
        Assert.NotNull(msg.LeaseExpiresAt);
        Assert.True(msg.LeaseExpiresAt >= before.AddMinutes(4.9));
    }

    [Fact]
    public void ReleaseLease_ClearsLeaseTokenAndExpiry()
    {
        var msg = OutboxMessage.Create(
            Guid.NewGuid(), "Type", "routing.key", "{}", Guid.NewGuid(), null, DateTime.UtcNow);
        msg.ClaimLease(Guid.NewGuid(), TimeSpan.FromMinutes(5));

        msg.ReleaseLease();

        Assert.Null(msg.LeaseToken);
        Assert.Null(msg.LeaseExpiresAt);
    }
}
