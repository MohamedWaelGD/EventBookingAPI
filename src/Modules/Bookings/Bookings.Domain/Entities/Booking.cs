using EventApp.SharedKernel;
using Bookings.Domain.Enums;

namespace Bookings.Domain.Entities;

public class Booking : AggregateRoot
{
    public Guid UserId { get; private set; }
    public Guid EventId { get; private set; }
    public BookingStatus Status { get; private set; }
    public decimal TotalAmount { get; private set; }
    public DateTimeOffset? ReservedUntil { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    private readonly List<BookingItem> _items = [];
    public IReadOnlyList<BookingItem> Items => _items.AsReadOnly();

    private Booking() { }

    public static Booking Create(Guid id, Guid userId, Guid eventId, BookingStatus status)
    {
        var booking = new Booking
        {
            Id = id,
            UserId = userId,
            EventId = eventId,
            Status = status,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        return booking;
    }

    public void AddItem(BookingItem item)
    {
        _items.Add(item);
        RecalculateTotal();
    }

    public void SetStatus(BookingStatus status)
    {
        Status = status;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void SetReservedUntil(DateTimeOffset? reservedUntil) => ReservedUntil = reservedUntil;

    public void ClaimPaymentProcessing()
    {
        if (Status != BookingStatus.Pending)
            throw new ConflictException($"Booking {Id} cannot claim payment processing from status {Status}.");
        if (!ReservedUntil.HasValue || ReservedUntil.Value <= DateTimeOffset.UtcNow)
            throw new ConflictException($"Booking {Id} reservation has expired.");
        SetStatus(BookingStatus.PaymentProcessing);
    }

    public void ConfirmFromPayment()
    {
        if (Status != BookingStatus.PaymentProcessing)
            throw new ConflictException($"Booking {Id} cannot confirm from status {Status}.");
        SetStatus(BookingStatus.Confirmed);
        SetReservedUntil(null);
    }

    public void ReleasePaymentProcessing()
    {
        if (Status != BookingStatus.PaymentProcessing)
            return;
        SetStatus(BookingStatus.Pending);
    }

    public void CancelPending(DateTimeOffset utcNow)
    {
        if (Status == BookingStatus.Pending && ReservedUntil.HasValue && ReservedUntil.Value > utcNow)
        {
            SetStatus(BookingStatus.Cancelled);
            return;
        }
        if (Status == BookingStatus.Pending && ReservedUntil.HasValue && ReservedUntil.Value <= utcNow)
        {
            SetStatus(BookingStatus.Expired);
            return;
        }
        throw new ConflictException($"Booking {Id} cannot be cancelled from status {Status}.");
    }

    public void ExpirePending(DateTimeOffset utcNow)
    {
        if (Status != BookingStatus.Pending || !ReservedUntil.HasValue || ReservedUntil.Value > utcNow)
            return;
        SetStatus(BookingStatus.Expired);
    }

    private void RecalculateTotal()
    {
        TotalAmount = _items.Sum(i => i.UnitPrice);
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
