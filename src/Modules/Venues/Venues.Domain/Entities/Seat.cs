using EventApp.SharedKernel;

namespace Venues.Domain.Entities;

public class Seat : Entity
{
    public Guid VenueId { get; private set; }
    public string Section { get; private set; } = string.Empty;
    public string Row { get; private set; } = string.Empty;
    public string Number { get; private set; } = string.Empty;
    public string Category { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }

    private Seat() { }

    public static Seat Create(Guid id, Guid venueId, string section, string row, string number, string category)
    {
        var seat = new Seat
        {
            Id = id,
            VenueId = venueId,
            Section = section,
            Row = row,
            Number = number,
            Category = category,
            CreatedAt = DateTimeOffset.UtcNow
        };
        return seat;
    }

    public void UpdateDetails(string section, string row, string number, string category)
    {
        Section = section;
        Row = row;
        Number = number;
        Category = category;
    }
}
