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

    public void UpdateDetails(
        string name,
        string description,
        DateTimeOffset startsAt,
        DateTimeOffset bookingClosesAt)
    {
        if (Status != EventStatus.Draft)
            throw new InvalidOperationException("Only draft events can be updated.");

        Name = name;
        Description = description;
        StartsAt = startsAt;
        BookingClosesAt = bookingClosesAt;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Publish()
    {
        if (Status != EventStatus.Draft)
            throw new InvalidOperationException("Only draft events can be published.");

        if (StartsAt <= DateTimeOffset.UtcNow)
            throw new InvalidOperationException("Cannot publish an event that has already started.");

        if (BookingClosesAt >= StartsAt)
            throw new InvalidOperationException("Booking close time must be before the event start time.");

        if (BookingClosesAt <= DateTimeOffset.UtcNow)
            throw new InvalidOperationException("Cannot publish an event whose booking deadline has already passed.");

        Status = EventStatus.Published;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Cancel()
    {
        if (Status == EventStatus.Cancelled)
            throw new InvalidOperationException("Event is already cancelled.");

        if (Status == EventStatus.Completed)
            throw new InvalidOperationException("Cannot cancel a completed event.");

        Status = EventStatus.Cancelled;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Complete()
    {
        if (Status != EventStatus.Published)
            throw new InvalidOperationException("Only published events can be completed.");

        Status = EventStatus.Completed;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void MarkUpdated()
    {
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
