using EventApp.SharedKernel;

namespace Bookings.Domain.Entities;

public class BookingItem : Entity
{
    public Guid BookingId { get; private set; }
    public Guid EventSeatId { get; private set; }
    public decimal UnitPrice { get; private set; }

    private BookingItem() { }

    public static BookingItem Create(Guid id, Guid bookingId, Guid eventSeatId, decimal unitPrice)
    {
        var item = new BookingItem
        {
            Id = id,
            BookingId = bookingId,
            EventSeatId = eventSeatId,
            UnitPrice = unitPrice
        };
        return item;
    }
}
