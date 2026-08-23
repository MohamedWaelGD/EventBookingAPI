using EventApp.SharedKernel;
using Bookings.Domain.Enums;

namespace Bookings.Domain.Entities;

public class EventSeat : AggregateRoot
{
    public Guid EventId { get; private set; }
    public Guid SeatId { get; private set; }
    public decimal Price { get; private set; }
    public EventSeatStatus Status { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    private EventSeat() { }

    public static EventSeat Create(Guid id, Guid eventId, Guid seatId, decimal price, EventSeatStatus status)
    {
        var eventSeat = new EventSeat
        {
            Id = id,
            EventId = eventId,
            SeatId = seatId,
            Price = price,
            Status = status
        };
        return eventSeat;
    }

    public void SetStatus(EventSeatStatus status) => Status = status;
}
