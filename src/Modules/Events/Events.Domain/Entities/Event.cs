using EventApp.SharedKernel;
using Events.Domain.Enums;

namespace Events.Domain.Entities;

public class Event : AggregateRoot
{
    public Guid VenueId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public DateTimeOffset StartsAt { get; private set; }
    public DateTimeOffset BookingClosesAt { get; private set; }
    public EventStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private Event() { }

    public static Event Create(
        Guid id,
        Guid venueId,
        string name,
        string description,
        DateTimeOffset startsAt,
        DateTimeOffset bookingClosesAt,
        EventStatus status)
    {
        var e = new Event
        {
            Id = id,
            VenueId = venueId,
            Name = name,
            Description = description,
            StartsAt = startsAt,
            BookingClosesAt = bookingClosesAt,
            Status = status,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        return e;
    }
}
