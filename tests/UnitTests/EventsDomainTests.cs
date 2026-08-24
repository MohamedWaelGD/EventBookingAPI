using Events.Domain.Entities;
using Events.Domain.Enums;

namespace UnitTests;

public class EventDomainTests
{
    private static readonly Guid TestVenueId = Guid.NewGuid();

    [Fact]
    public void Create_SetsAllPropertiesAndDraftStatus()
    {
        var startsAt = DateTimeOffset.UtcNow.AddDays(30);
        var closesAt = DateTimeOffset.UtcNow.AddDays(25);

        var ev = Event.Create(Guid.NewGuid(), TestVenueId, "Concert", "Description", startsAt, closesAt, EventStatus.Draft);

        Assert.Equal("Concert", ev.Name);
        Assert.Equal("Description", ev.Description);
        Assert.Equal(TestVenueId, ev.VenueId);
        Assert.Equal(startsAt, ev.StartsAt);
        Assert.Equal(closesAt, ev.BookingClosesAt);
        Assert.Equal(EventStatus.Draft, ev.Status);
        Assert.NotEqual(default, ev.CreatedAt);
        Assert.True(Math.Abs((ev.CreatedAt - ev.UpdatedAt).TotalMilliseconds) < 1);
    }

    [Fact]
    public void UpdateDetails_WhenDraft_UpdatesFieldsAndUpdatedAt()
    {
        var ev = Event.Create(Guid.NewGuid(), TestVenueId, "Draft", "Desc",
            DateTimeOffset.UtcNow.AddDays(30), DateTimeOffset.UtcNow.AddDays(25), EventStatus.Draft);

        var originalUpdatedAt = ev.UpdatedAt;
        Thread.Sleep(10);

        ev.UpdateDetails("Updated", "New Desc", ev.StartsAt.AddDays(1), ev.BookingClosesAt.AddDays(1));

        Assert.Equal("Updated", ev.Name);
        Assert.Equal("New Desc", ev.Description);
        Assert.True(ev.UpdatedAt > originalUpdatedAt);
    }

    [Theory]
    [InlineData(EventStatus.Published)]
    [InlineData(EventStatus.Cancelled)]
    [InlineData(EventStatus.Completed)]
    public void UpdateDetails_NonDraft_Throws(EventStatus status)
    {
        var ev = Event.Create(Guid.NewGuid(), TestVenueId, "Event", "Desc",
            DateTimeOffset.UtcNow.AddDays(30), DateTimeOffset.UtcNow.AddDays(25), status);

        Assert.Throws<InvalidOperationException>(() =>
            ev.UpdateDetails("New", "New Desc", ev.StartsAt, ev.BookingClosesAt));
    }

    [Fact]
    public void Publish_DraftEvent_SetsPublishedStatus()
    {
        var startsAt = DateTimeOffset.UtcNow.AddDays(30);
        var closesAt = DateTimeOffset.UtcNow.AddDays(20);

        var ev = Event.Create(Guid.NewGuid(), TestVenueId, "Event", "Desc", startsAt, closesAt, EventStatus.Draft);

        ev.Publish();

        Assert.Equal(EventStatus.Published, ev.Status);
    }

    [Fact]
    public void Publish_AlreadyStarted_Throws()
    {
        var ev = Event.Create(Guid.NewGuid(), TestVenueId, "Event", "Desc",
            DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(-2), EventStatus.Draft);

        Assert.Throws<InvalidOperationException>(() => ev.Publish());
    }

    [Fact]
    public void Publish_BookingClosesAfterStart_Throws()
    {
        var ev = Event.Create(Guid.NewGuid(), TestVenueId, "Event", "Desc",
            DateTimeOffset.UtcNow.AddDays(10), DateTimeOffset.UtcNow.AddDays(15), EventStatus.Draft);

        Assert.Throws<InvalidOperationException>(() => ev.Publish());
    }

    [Fact]
    public void Publish_BookingClosesInPast_Throws()
    {
        var ev = Event.Create(Guid.NewGuid(), TestVenueId, "Event", "Desc",
            DateTimeOffset.UtcNow.AddDays(30), DateTimeOffset.UtcNow.AddDays(-1), EventStatus.Draft);

        Assert.Throws<InvalidOperationException>(() => ev.Publish());
    }

    [Theory]
    [InlineData(EventStatus.Published)]
    [InlineData(EventStatus.Cancelled)]
    public void Publish_NonDraft_Throws(EventStatus status)
    {
        var startsAt = DateTimeOffset.UtcNow.AddDays(30);
        var closesAt = DateTimeOffset.UtcNow.AddDays(20);
        var ev = Event.Create(Guid.NewGuid(), TestVenueId, "Event", "Desc", startsAt, closesAt, status);

        Assert.Throws<InvalidOperationException>(() => ev.Publish());
    }

    [Fact]
    public void Cancel_DraftOrPublished_SetsCancelled()
    {
        var startsAt = DateTimeOffset.UtcNow.AddDays(30);
        var closesAt = DateTimeOffset.UtcNow.AddDays(25);
        var ev = Event.Create(Guid.NewGuid(), TestVenueId, "Event", "Desc", startsAt, closesAt, EventStatus.Draft);

        ev.Cancel();
        Assert.Equal(EventStatus.Cancelled, ev.Status);
    }

    [Fact]
    public void Cancel_AlreadyCancelled_Throws()
    {
        var ev = Event.Create(Guid.NewGuid(), TestVenueId, "Event", "Desc",
            DateTimeOffset.UtcNow.AddDays(30), DateTimeOffset.UtcNow.AddDays(25), EventStatus.Cancelled);

        Assert.Throws<InvalidOperationException>(() => ev.Cancel());
    }

    [Fact]
    public void Cancel_Completed_Throws()
    {
        var ev = Event.Create(Guid.NewGuid(), TestVenueId, "Event", "Desc",
            DateTimeOffset.UtcNow.AddDays(-30), DateTimeOffset.UtcNow.AddDays(-35), EventStatus.Completed);

        Assert.Throws<InvalidOperationException>(() => ev.Cancel());
    }

    [Fact]
    public void Complete_Published_SetsCompleted()
    {
        var ev = Event.Create(Guid.NewGuid(), TestVenueId, "Event", "Desc",
            DateTimeOffset.UtcNow.AddDays(30), DateTimeOffset.UtcNow.AddDays(20), EventStatus.Published);

        ev.Complete();
        Assert.Equal(EventStatus.Completed, ev.Status);
    }

    [Theory]
    [InlineData(EventStatus.Draft)]
    [InlineData(EventStatus.Cancelled)]
    [InlineData(EventStatus.Completed)]
    public void Complete_NonPublished_Throws(EventStatus status)
    {
        var ev = Event.Create(Guid.NewGuid(), TestVenueId, "Event", "Desc",
            DateTimeOffset.UtcNow.AddDays(30), DateTimeOffset.UtcNow.AddDays(25), status);

        Assert.Throws<InvalidOperationException>(() => ev.Complete());
    }
}
