namespace Bookings.Domain.Enums;

public enum BookingStatus
{
    Pending = 0,
    Confirmed = 1,
    Expired = 2,
    Cancelled = 3,
    PaymentFailed = 4,
    PaymentProcessing = 5
}
