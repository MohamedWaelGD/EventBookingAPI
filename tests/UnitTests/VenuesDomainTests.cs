using Venues.Domain.Entities;

namespace UnitTests;

public class VenueDomainTests
{
    [Fact]
    public void Create_SetsAllProperties()
    {
        var venue = Venue.Create(Guid.NewGuid(), "Grand Theater", "123 Main St");

        Assert.Equal("Grand Theater", venue.Name);
        Assert.Equal("123 Main St", venue.Address);
        Assert.NotEqual(default, venue.CreatedAt);
    }

    [Fact]
    public void UpdateDetails_UpdatesNameAndAddress()
    {
        var venue = Venue.Create(Guid.NewGuid(), "Old Name", "Old Address");

        venue.UpdateDetails("New Name", "New Address");

        Assert.Equal("New Name", venue.Name);
        Assert.Equal("New Address", venue.Address);
    }
}

public class SeatDomainTests
{
    [Fact]
    public void Create_SetsAllProperties()
    {
        var venueId = Guid.NewGuid();
        var seat = Seat.Create(Guid.NewGuid(), venueId, "A", "1", "5", "VIP");

        Assert.Equal(venueId, seat.VenueId);
        Assert.Equal("A", seat.Section);
        Assert.Equal("1", seat.Row);
        Assert.Equal("5", seat.Number);
        Assert.Equal("VIP", seat.Category);
        Assert.NotEqual(default, seat.CreatedAt);
    }

    [Fact]
    public void UpdateDetails_UpdatesAllFields()
    {
        var seat = Seat.Create(Guid.NewGuid(), Guid.NewGuid(), "A", "1", "5", "VIP");

        seat.UpdateDetails("B", "2", "10", "Regular");

        Assert.Equal("B", seat.Section);
        Assert.Equal("2", seat.Row);
        Assert.Equal("10", seat.Number);
        Assert.Equal("Regular", seat.Category);
    }
}
