namespace EventApp.Contracts.Configuration;

public sealed class BookingOptions
{
    public const string SectionName = "Bookings";
    public int ReservationDurationMinutes { get; set; } = 10;
    public int ExpirationIntervalSeconds { get; set; } = 15;
}
