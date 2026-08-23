using EventApp.SharedKernel;

namespace Venues.Domain.Entities;

public class Venue : AggregateRoot
{
    public string Name { get; private set; } = string.Empty;
    public string Address { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }

    private Venue() { }

    public static Venue Create(Guid id, string name, string address)
    {
        var venue = new Venue
        {
            Id = id,
            Name = name,
            Address = address,
            CreatedAt = DateTimeOffset.UtcNow
        };
        return venue;
    }

    public void UpdateDetails(string name, string address)
    {
        Name = name;
        Address = address;
    }
}
